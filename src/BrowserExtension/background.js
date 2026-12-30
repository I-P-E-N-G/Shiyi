const menuId = "shiyi-page";
const host = "com.shiyi.translation";
const statusPages = new Set();
let statusHost;
let statusTimer;
let status = "connecting";
let badgeArt;

function loadBadgeArt() {
  badgeArt ??= fetch(chrome.runtime.getURL("icon.png"))
    .then(response => response.arrayBuffer())
    .then(bytes => btoa(String.fromCharCode(...new Uint8Array(bytes))))
    .catch(() => "");
  return badgeArt;
}

function reportStatus(next) {
  status = next;
  for (const page of statusPages) {
    try { page.postMessage({ status }); } catch {}
  }
}

function connectStatus() {
  statusTimer = undefined;
  if (!statusPages.size || statusHost)
    return;
  const connection = chrome.runtime.connectNative(host);
  statusHost = connection;
  connection.onMessage.addListener(reply => {
    reportStatus(reply.connected ? "connected" : "offline");
  });
  connection.onDisconnect.addListener(() => {
    const detail = chrome.runtime.lastError?.message ?? "";
    if (statusHost !== connection)
      return;
    statusHost = undefined;
    reportStatus(/not found|not registered|forbidden/i.test(detail) ? "missing" : "offline");
    if (statusPages.size)
      statusTimer = setTimeout(connectStatus, 4000);
  });
  connection.postMessage({ kind: "status" });
}

function observeStatus(page) {
  statusPages.add(page);
  page.postMessage({ status });
  page.onDisconnect.addListener(() => {
    statusPages.delete(page);
    if (!statusPages.size) {
      clearTimeout(statusTimer);
      statusTimer = undefined;
      const connection = statusHost;
      statusHost = undefined;
      connection?.disconnect();
      status = "connecting";
    }
  });
  if (statusTimer === undefined)
    connectStatus();
}

chrome.runtime.onInstalled.addListener(() => {
  chrome.contextMenus.removeAll(() => {
    chrome.contextMenus.create({
      id: menuId,
      title: chrome.i18n.getMessage("Action"),
      contexts: ["page", "selection", "link"],
      documentUrlPatterns: ["http://*/*", "https://*/*"]
    });
  });
});

chrome.contextMenus.onClicked.addListener((info, tab) => {
  if (info.menuItemId === menuId && tab?.id != null)
    void showPanel(tab.id);
});

chrome.action.onClicked.addListener(tab => {
  if (tab.id != null)
    void showPanel(tab.id);
});

function webHost(url) {
  if (!/^https?:\/\//i.test(url ?? ""))
    return "";
  return new URL(url).hostname;
}

function siteKey(hostname) {
  return "site:" + hostname;
}

async function readPolicy(hostname) {
  const key = siteKey(hostname);
  const saved = await chrome.storage.local.get(["continuous", key]);
  const site = ["always", "never"].includes(saved[key]) ? saved[key] : "default";
  const continuous = saved.continuous === true;
  return { continuous, site, enabled: site === "always" || (site === "default" && continuous) };
}

async function savePolicy(hostname, setting, value) {
  const global = setting === "continuous";
  if (global ? typeof value !== "boolean" :
      setting !== "site" || !["default", "always", "never"].includes(value))
    throw new Error("Invalid translation preference");

  // Request access only on an explicit switch/radio click, before any asynchronous storage work.
  if (global ? value : value === "always") {
    const origins = [global ? "*://*/*" : `*://${hostname}/*`];
    if (!await chrome.permissions.request({ origins }))
      return { denied: true };
  }
  const key = global ? "continuous" : siteKey(hostname);
  if (value === "default")
    await chrome.storage.local.remove(key);
  else
    await chrome.storage.local.set({ [key]: value });
  return readPolicy(hostname);
}

chrome.runtime.onMessage.addListener((message, sender, respond) => {
  if (message?.kind !== "shiyi-policy" || sender.id !== chrome.runtime.id || !sender.tab || sender.frameId !== 0)
    return;
  const hostname = webHost(sender.url);
  if (!hostname)
    return;
  savePolicy(hostname, message.setting, message.value)
    .then(respond, () => respond({ error: true }));
  return true;
});

// If access is revoked in browser settings, let the next click request it again.
chrome.permissions.onRemoved.addListener(async ({ origins }) => {
  if (!origins?.length)
    return;
  const saved = await chrome.storage.local.get(null);
  const reset = [];
  if (saved.continuous && !await chrome.permissions.contains({ origins: ["*://*/*"] }))
    reset.push("continuous");
  for (const [key, rule] of Object.entries(saved)) {
    if (key.startsWith("site:") && rule === "always" &&
        !await chrome.permissions.contains({ origins: [`*://${key.slice(5)}/*`] }))
      reset.push(key);
  }
  if (reset.length)
    await chrome.storage.local.remove(reset);
});

// Skip background tabs until activated so they do not compete for the local model.
async function autoShow(tab) {
  if (!tab.active || tab.status !== "complete" || tab.id == null)
    return;
  const hostname = webHost(tab.url);
  if (hostname && (await readPolicy(hostname)).enabled)
    await showPanel(tab.id, hostname);
}

chrome.tabs.onUpdated.addListener((id, change, tab) => {
  if (change.status === "complete")
    void autoShow(tab).catch(() => {});
});
chrome.tabs.onActivated.addListener(({ tabId }) => {
  void chrome.tabs.get(tabId).then(autoShow).catch(() => {});
});

async function showPanel(tabId, automaticHost = "") {
  try {
    const [injection] = await chrome.scripting.executeScript({ target: { tabId }, files: ["panel.js"] });
    const { hostname, handled } = injection.result;
    if (automaticHost && (hostname !== automaticHost || handled))
      return;
    const [saved, badge, defaults, policy] = await Promise.all([
      chrome.storage.local.get({ source: "", target: "", bilingual: false }),
      loadBadgeArt(),
      chrome.runtime.sendNativeMessage(host, { kind: "preferences" }).catch(() => null),
      readPolicy(hostname)
    ]);
    if (automaticHost && !policy.enabled)
      return;
    const preferences = {
      source: defaults?.source ?? saved.source,
      target: defaults?.target ?? saved.target,
      bilingual: saved.bilingual,
      policy,
      autoTranslate: automaticHost ? true : policy.site !== "never" && (defaults?.autoTranslate ?? true),
      sceneAware: defaults?.sceneAware ?? true
    };
    const destination = injection.documentId ? { documentId: injection.documentId } : { frameId: injection.frameId };
    await chrome.tabs.sendMessage(tabId, { kind: "shiyi-show", preferences, badge, automatic: !!automaticHost }, destination);
    await chrome.action.setBadgeText({ tabId, text: "" });
    await chrome.action.setTitle({ tabId, title: chrome.i18n.getMessage("Action") });
  } catch {
    if (automaticHost)
      return;
    await chrome.action.setBadgeText({ tabId, text: "!" }).catch(() => {});
    await chrome.action.setTitle({ tabId, title: chrome.i18n.getMessage("Unavailable") }).catch(() => {});
  }
}

chrome.runtime.onConnect.addListener(page => {
  if (page.sender?.id !== chrome.runtime.id || !page.sender.tab)
    return;
  if (page.name === "shiyi-status") {
    observeStatus(page);
    return;
  }
  if (page.name !== "shiyi-translate")
    return;

  let native;
  let pending = false;
  page.onDisconnect.addListener(() => native?.disconnect());
  page.onMessage.addListener(({ texts, source, target, context }) => {
    if (pending)
      return;
    if (!Array.isArray(texts) || texts.length < 1 || texts.length > 10 ||
        texts.some(text => typeof text !== "string" || !text.trim()) ||
        texts.reduce((size, text) => size + text.length, 0) > 12_000) {
      page.postMessage({ error: chrome.i18n.getMessage("Failed") });
      return;
    }

    try {
      if (!native) {
        native = chrome.runtime.connectNative(host);
        native.onMessage.addListener(reply => {
          pending = false;
          page.postMessage(reply);
        });
        native.onDisconnect.addListener(() => {
          const detail = chrome.runtime.lastError?.message ?? "";
          native = null;
          if (!pending)
            return;
          pending = false;
          const error = /not found|not registered|forbidden/i.test(detail)
            ? chrome.i18n.getMessage("InstallApp")
            : chrome.i18n.getMessage("Disconnected");
          try { page.postMessage({ error }); } catch {}
        });
      }
      pending = true;
      native.postMessage({ kind: "page", texts, source, target, context });
    } catch {
      pending = false;
      page.postMessage({ error: chrome.i18n.getMessage("OpenApp") });
    }
  });
});
