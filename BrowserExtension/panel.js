(() => {
  if (globalThis.shiyiPageInstalled)
    return globalThis.shiyiPageInstalled();

  const msg = key => chrome.i18n.getMessage(key);
  const excluded = "script,style,noscript,template,textarea,input,select,pre,code,svg,math,[translate=no i],.notranslate,[aria-hidden=true i],[role=textbox]";
  const paragraph = "p,h1,h2,h3,h4,h5,h6,li,dt,dd,blockquote,figcaption,td,th,button,label,summary,div,article,section,nav,header,footer,main,aside,nav a,[role=tab],[role=menuitem],[role=button],[role=heading]";
  const translationLine = "[data-shiyi-translation]";
  const batchBytes = 1800;
  const encoder = new TextEncoder();
  // Older Chromium versions lack toWellFormed. Slicing context may cut a surrogate pair.
  const wellFormed = text => text.toWellFormed?.() ?? text.replace(/[\uD800-\uDFFF]/gu, "\uFFFD");
  let view;
  let current;
  let floatingPosition;
  let dismissed = false;
  globalThis.shiyiPageInstalled = () => ({ hostname: location.hostname, handled: !!view || dismissed });

  chrome.runtime.onMessage.addListener((message, sender, respond) => {
    if (message.kind !== "shiyi-show")
      return;
    if (message.automatic && (view || dismissed)) {
      respond({ shown: !!view });
      return;
    }
    dismissed = false;
    if (!view)
      view = createView(message.preferences, message.badge);
    view.sceneAware = message.preferences?.sceneAware !== false;
    if (current && current.sceneAware !== view.sceneAware)
      restore();
    if (!current) {
      if (message.preferences?.autoTranslate === false)
        setToggle(false);
      else
        start();
    }
    respond({ shown: true });
  });

  function createView(preferences, badge) {
    const host = document.createElement("div");
    host.style.cssText = "all:initial;position:fixed;top:14px;right:14px;z-index:2147483647";
    const shadow = host.attachShadow({ mode: "closed" });
    const languages = ["简体中文", "繁體中文", "英语", "日语", "韩语", "法语", "德语", "西班牙语"];
    const names = ["LangHans", "LangHant", "LangEn", "LangJa", "LangKo", "LangFr", "LangDe", "LangEs"];
    const options = languages.map((language, i) => `<option value="${language}">${msg(names[i])}</option>`).join("");
    shadow.innerHTML = `
      <style>
        .widget{--ink:#1e293a;--accent:#315c96;--mist:#eaf2ff;direction:ltr;
          position:relative;width:34px;height:34px;font:12px/1.45 "Segoe UI","Microsoft YaHei UI",sans-serif;
          color:var(--ink);color-scheme:light}
        button,select{box-sizing:border-box;font:inherit;color:inherit;cursor:pointer}
        button:focus-visible{outline:2px solid #557caf;outline-offset:1px}
        select:focus-visible{outline:1px solid #87a8d3;outline-offset:0}
        .trigger{position:relative;isolation:isolate;display:grid;place-items:center;width:34px;height:34px;
          border:0;border-radius:50%;padding:0;background:#2e496f;color:#fff;font-size:15px;font-weight:650;
          box-shadow:0 2px 7px #233b6340,0 0 0 1px #ffffff73;cursor:grab;touch-action:none;user-select:none;
          transition:box-shadow .18s ease,filter .18s ease}
        .trigger:hover,.trigger[aria-expanded=true]{box-shadow:0 4px 11px #233b6350,0 0 0 2px #cbdcf680;filter:brightness(1.06)}
        .trigger[data-dragging]{cursor:grabbing;box-shadow:0 5px 14px #233b6350}
        .trigger canvas{width:32px;height:32px;display:block;border-radius:50%;pointer-events:none}
        .trigger[data-busy]::before{content:"";position:absolute;z-index:-1;inset:-3px;border-radius:50%;
          background:conic-gradient(from 0deg,#d5e5f733 16%,#c7dcf5 43%,#4e85c7 66%,#d5e5f730 84%,#d5e5f733 100%);
          mask:radial-gradient(farthest-side,transparent calc(100% - 2px),#000 0);
          filter:drop-shadow(0 0 2px #7eafe8);animation:shiyi-halo 1.45s linear infinite;pointer-events:none}
        @keyframes shiyi-halo{to{transform:rotate(360deg)}}
        .trigger[data-warning]::after{content:"";position:absolute;top:-1px;right:-1px;width:7px;height:7px;
          background:#d98d35;border:1.5px solid #fff;border-radius:50%}
        .popover-wrap{position:absolute;left:var(--popover-x,0px);top:100%;width:max-content;padding-top:8px}
        .popover-wrap[data-above]{--entrance-y:4px;bottom:100%;top:auto;padding:0 0 8px}
        .popover{position:relative;box-sizing:border-box;width:min(${chrome.i18n.getUILanguage().startsWith("zh") ? 226 : 277}px,calc(100vw - 28px));padding:10px;
          border:1px solid #dce4ef;border-radius:15px 11px 15px 15px;background:#fff;box-shadow:0 7px 23px #233b632b;
          transform-origin:var(--popover-pivot,85%) top;animation:shiyi-open .19s cubic-bezier(.2,.72,.3,1)}
        .popover::before{content:"";position:absolute;top:-5px;left:var(--popover-pivot,85%);width:8px;height:8px;
          background:#fff;border:solid #dce4ef;border-width:1px 0 0 1px;transform:translateX(-50%) rotate(45deg)}
        .popover-wrap[data-above] .popover{transform-origin:var(--popover-pivot,85%) bottom}
        .popover-wrap[data-above] .popover::before{top:auto;bottom:-5px;transform:translateX(-50%) rotate(225deg)}
        @keyframes shiyi-open{
          from{opacity:0;transform:translateY(var(--entrance-y,-4px)) scale(.96)}
          to{opacity:1;transform:translateY(0) scale(1)}
        }
        .heading{display:flex;align-items:center;justify-content:space-between;gap:6px;margin:0 2px 8px}
        .heading strong{font-size:13px;font-weight:650;letter-spacing:.02em}
        .languages{padding:3px;border-radius:9px;background:#edf3fc}
        label{position:relative;display:flex;align-items:center;height:31px;padding:0 8px;border-radius:7px;color:#52647f}
        .languages label::after{content:"";position:absolute;right:10px;top:11px;width:5px;height:5px;border:solid #526d90;
          border-width:0 1.4px 1.4px 0;transform:rotate(45deg);pointer-events:none;transition:transform .15s}
        label:hover{background:#e2edfc}
        label:has(select:open){background:white;box-shadow:0 0 0 1px #c7d8ef}
        label:has(select:open)::after{transform:translateY(3px) rotate(225deg)}
        select{appearance:none;position:absolute;inset:0;width:100%;height:100%;padding:0 25px 0 ${chrome.i18n.getUILanguage().startsWith("zh") ? 60 : 115}px;border:0;border-radius:7px;
          background:transparent;color:#2b456a;text-align:right;text-align-last:right;text-overflow:ellipsis}
        @supports (appearance:base-select){
          select,select::picker(select){appearance:base-select}
          select{justify-content:flex-end;align-items:center}
          select::picker-icon{display:none}
          select::picker(select){
            position-area:bottom span-left;justify-self:end;position-try-fallbacks:flip-block,flip-inline,flip-block flip-inline;
            box-sizing:border-box;width:calc(anchor-size(width) + 28px);min-width:0;margin:6px -14px;padding:6px;
            border:1px solid #dce4ef;border-radius:12px;background:white;box-shadow:0 6px 20px #233b6326;
            color:var(--ink);font:inherit;scrollbar-width:thin;scrollbar-color:#b4c4da transparent}
          select:open::picker(select){display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:3px}
          option{display:flex;align-items:center;justify-content:space-between;gap:2px;min-height:30px;padding:0 8px;
            border-radius:7px;cursor:pointer;text-align:left;text-align-last:auto;color:#344762}
          option:first-child{grid-column:1/-1;position:relative;margin-bottom:7px}
          option:first-child::after{content:"";position:absolute;inset:auto 6px -6px;height:1px;background:#e8eef6}
          option:hover{background:#f1f5fa}
          option:checked{background:var(--mist);color:#214e87;font-weight:600}
          option:focus-visible{outline:1px solid #87a8d3;outline-offset:-1px}
          option::checkmark{content:"";order:1;width:8px;height:4px;border:solid var(--accent);
            border-width:0 0 1.6px 1.6px;transform:translateY(-1px) rotate(-45deg)}
        }
        .settings{max-height:var(--available,calc(100vh - 136px));overflow-y:auto;scrollbar-width:thin;scrollbar-color:#bccadd transparent}
        .switch{display:flex;align-items:center;justify-content:space-between;width:100%;min-height:32px;text-align:left;
          padding:6px 6px 6px 10px;margin-top:3px;border:0;border-radius:7px;background:transparent;color:#344762}
        .switch:hover{background:#f1f5fa}
        .switch span{flex:none;width:30px;padding:2px;background:#a5b2c5;border-radius:12px}
        .switch span::after{content:"";display:block;width:14px;height:14px;background:white;border-radius:50%}
        .switch[aria-checked=true] span{background:var(--accent)}
        .switch[aria-checked=true] span::after{transform:translateX(16px)}
        .switch small{display:block;color:#64758f;font-size:11px;margin-top:2px}
        .site{border-top:1px solid #e5ebf4;padding-top:8px;margin-top:6px}
        .site .heading{margin:0 7px 6px}
        #hostname{max-width:52%;color:#64758f;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
        .site label{cursor:pointer;height:29px;color:#344762}
        .site label:has(:checked){color:#214e87;background:var(--mist)}
        .site input{margin:0 9px 0 0;accent-color:var(--accent);cursor:pointer}
        #policy-error{margin:5px 6px;color:#9b520a;font-size:11px}
        .actions{display:flex;align-items:center;justify-content:space-between;gap:6px;margin:5px 0 0;
          border-top:1px solid #e5ebf4;padding-top:8px}
        .connection{display:flex;align-items:center;gap:5px;margin:0;color:#5e718a;font-size:11px}
        .connection::before{content:"";width:6px;height:6px;border-radius:50%;background:#94a2bb}
        .connection[data-status=connected]::before{background:#39a879}
        .connection[data-status=offline]::before,.connection[data-status=missing]::before{background:#cd8b42}
        .control{padding:0 8px;height:27px;border:0;border-radius:7px;background:transparent;transition:background .15s ease}
        .control:hover{background:#edf2fb}
        #toggle{padding:0 10px;border-radius:16px;color:#214e87;font-weight:600;background:var(--mist)}
        #toggle:hover{background:#dceaff}
        #close{flex:0 0 26px;padding:0;color:#73839b;font-size:18px;line-height:1}
        .notice{display:flex;align-items:center;gap:6px;margin-top:8px;padding:5px 6px;
          border-radius:6px;background:#f1f4fa;color:#485c7b}
        .notice p{margin:0;overflow-wrap:anywhere}
        #retry{flex:none;color:#3c4aa0}
        .sr-only{position:absolute;width:1px;height:1px;padding:0;margin:-1px;overflow:hidden;clip-path:inset(50%)}
        @media(prefers-reduced-motion:reduce){
          .trigger[data-busy]::before,.popover{animation:none}
          .trigger,.control,label::after{transition:none}
        }
        [hidden]{display:none!important}
      </style>
      <section id="widget" class="widget" aria-label="${msg('Action')}">
        <button id="trigger" type="button" class="trigger" aria-label="${msg('Settings')}" aria-expanded="false" aria-controls="popover">
          <span id="fallback-icon" aria-hidden="true">A</span><canvas id="brand-icon" width="64" height="64" aria-hidden="true" hidden></canvas>
        </button>
        <span id="status" class="sr-only" role="status"></span>
        <div id="popover" class="popover-wrap" hidden>
          <div class="popover">
            <div class="heading"><strong>${msg('AppName')}</strong><p id="connection" class="connection" role="status">${msg('Connecting')}</p></div>
            <div class="settings">
              <div class="languages">
                <label>${msg('Source')}<select id="source"><option value="">${msg('Detect')}</option>${options}</select></label>
                <label>${msg('Target')}<select id="target"><option value="" title="${msg('UseGeneral')}">${msg('UseGeneral')}</option>${options}</select></label>
              </div>
              <button type="button" id="bilingual" class="switch" role="switch" aria-checked="false">${msg('Bilingual')}<span aria-hidden="true"></span></button>
              <button type="button" id="continuous" class="switch" role="switch" aria-checked="false" aria-label="${msg('Continuous')}">
                <div>${msg('Continuous')}<small>${msg('ContinuousHint')}</small></div><span aria-hidden="true"></span>
              </button>
              <div class="site" role="radiogroup" aria-label="${msg('Site')}">
                <div class="heading"><strong>${msg('Site')}</strong><span id="hostname"></span></div>
                <label><input type="radio" name="site" value="default">${msg('Follow')}</label>
                <label><input type="radio" name="site" value="always">${msg('Always')}</label>
                <label><input type="radio" name="site" value="never">${msg('Exclude')}</label>
              </div>
              <p id="policy-error" role="alert" hidden></p>
            </div>
            <div class="actions">
              <button type="button" id="toggle" class="control">${msg('Restore')}</button>
              <button type="button" id="close" class="control" title="${msg('ClosePanel')}" aria-label="${msg('ClosePanel')}">×</button>
            </div>
            <div id="notice" class="notice" hidden>
              <p id="warning"></p>
              <button type="button" id="retry" class="control" hidden>${msg('Retry')}</button>
            </div>
          </div>
        </div>
      </section>`;
    document.documentElement.append(host);
    if (badge)
      void drawBadge(shadow, badge);
    const widget = shadow.getElementById("widget");
    const trigger = shadow.getElementById("trigger");
    const popover = shadow.getElementById("popover");
    const status = shadow.getElementById("status");
    const source = shadow.getElementById("source");
    const target = shadow.getElementById("target");
    const toggle = shadow.getElementById("toggle");
    const bilingual = shadow.getElementById("bilingual");
    bilingual.setAttribute("aria-checked", String(preferences?.bilingual === true));
    const retry = shadow.getElementById("retry");
    const notice = shadow.getElementById("notice");
    const warning = shadow.getElementById("warning");
    const connection = shadow.getElementById("connection");
    source.value = languages.includes(preferences?.source) ? preferences.source : "";
    target.value = languages.includes(preferences?.target) ? preferences.target : "";

    let hovering = false;
    let pinned = false;
    let drag;
    let dragged = false;

    function positionPopover() {
      const anchor = host.getBoundingClientRect();
      const below = innerHeight - anchor.bottom;
      const available = Math.max(below, anchor.top) - 110 - (notice.hidden ? 0 : notice.offsetHeight);
      popover.style.setProperty("--available", Math.max(80, available) + "px");
      const width = popover.offsetWidth;
      const left = Math.max(6, Math.min(anchor.right - width, innerWidth - width - 6));
      popover.style.setProperty("--popover-x", `${left - anchor.left}px`);
      popover.style.setProperty("--popover-pivot", `${anchor.left + anchor.width / 2 - left}px`);
      popover.toggleAttribute("data-above", innerHeight - anchor.bottom < popover.offsetHeight &&
        anchor.top > innerHeight - anchor.bottom);
    }

    function place(left, top) {
      const { width, height } = host.getBoundingClientRect();
      const x = Math.max(6, Math.min(left, innerWidth - width - 6));
      const y = Math.max(6, Math.min(top, innerHeight - height - 6));
      floatingPosition = { x, y };
      host.style.left = `${x}px`;
      host.style.top = `${y}px`;
      host.style.right = "auto";
      if (!popover.hidden)
        positionPopover();
    }

    function updatePopover() {
      popover.hidden = !hovering && !pinned;
      trigger.setAttribute("aria-expanded", String(!popover.hidden));
      if (!popover.hidden)
        positionPopover();
    }

    widget.addEventListener("pointerenter", event => {
      if (event.pointerType === "mouse" && !drag) {
        hovering = true;
        updatePopover();
      }
    });
    widget.addEventListener("pointerleave", () => {
      hovering = false;
      updatePopover();
    });
    trigger.onclick = event => {
      if (dragged && event.detail) {
        dragged = false;
        return;
      }
      pinned = !pinned;
      if (!pinned)
        hovering = false;
      updatePopover();
    };
    trigger.addEventListener("pointerdown", event => {
      if (!event.isPrimary || event.button !== 0)
        return;
      const anchor = host.getBoundingClientRect();
      drag = { id: event.pointerId, x: event.clientX, y: event.clientY, left: anchor.left, top: anchor.top };
      dragged = false;
      trigger.setPointerCapture(event.pointerId);
    });
    trigger.addEventListener("pointermove", event => {
      if (drag?.id !== event.pointerId)
        return;
      const dx = event.clientX - drag.x;
      const dy = event.clientY - drag.y;
      if (!dragged && Math.hypot(dx, dy) < 4)
        return;
      if (!dragged) {
        pinned = hovering = false;
        trigger.setAttribute("data-dragging", "");
        updatePopover();
      }
      dragged = true;
      place(drag.left + dx, drag.top + dy);
    });
    trigger.addEventListener("lostpointercapture", () => {
      drag = undefined;
      trigger.removeAttribute("data-dragging");
    });
    popover.addEventListener("pointerdown", () => { pinned = true; });
    const listeners = new AbortController();
    const policy = bindPolicy(shadow, preferences?.policy, listeners.signal);
    watchConnection(connection, listeners.signal);
    if (floatingPosition)
      place(floatingPosition.x, floatingPosition.y);
    window.addEventListener("resize", () => {
      if (floatingPosition)
        place(floatingPosition.x, floatingPosition.y);
      else if (!popover.hidden)
        positionPopover();
    }, { signal: listeners.signal });
    document.addEventListener("pointerdown", event => {
      if (!event.composedPath().includes(host)) {
        pinned = hovering = false;
        updatePopover();
      }
    }, { capture: true, signal: listeners.signal });
    widget.addEventListener("focusout", event => {
      if (event.relatedTarget && !widget.contains(event.relatedTarget)) {
        pinned = false;
        updatePopover();
      }
    });
    widget.addEventListener("keydown", event => {
      if (event.key === "Escape" && !popover.hidden) {
        event.stopPropagation();
        if (event.target.closest("option") || (CSS.supports("selector(:open)") && popover.querySelector("select:open")))
          return;
        pinned = hovering = false;
        trigger.focus();
        updatePopover();
      }
    });

    shadow.getElementById("close").onclick = () => {
      dismissed = true;
      restore();
      listeners.abort();
      host.remove();
      view = null;
    };
    toggle.onclick = () => current ? restore() : start();
    bilingual.onclick = () => {
      const enabled = bilingual.getAttribute("aria-checked") !== "true";
      bilingual.setAttribute("aria-checked", String(enabled));
      void chrome.storage.local.set({ bilingual: enabled }).catch(() => {});
      if (current)
        changeReadingMode(current, enabled);
    };
    retry.onclick = () => {
      if (!current)
        return;
      current.failed = false;
      current.roots.add(document.body);
      setStatus(msg("Connecting"), { busy: true });
      schedule(current);
    };
    function saveLanguages(event) {
      void chrome.storage.local.set({ [event.target.id]: event.target.value }).catch(() => {});
      if (current) {
        restore();
        start();
      }
    }
    source.onchange = target.onchange = saveLanguages;
    return { status, source, target, toggle, bilingual, retry, notice, warning, trigger, policy };
  }

  function bindPolicy(shadow, initial, signal) {
    const policy = { continuous: false, site: "default", ...initial };
    const continuous = shadow.getElementById("continuous");
    const radios = [...shadow.querySelectorAll("input[name=site]")];
    const error = shadow.getElementById("policy-error");
    const hostname = shadow.getElementById("hostname");
    hostname.textContent = hostname.title = location.hostname;
    const key = "site:" + location.hostname;
    let pendingStart = false;

    function draw() {
      continuous.setAttribute("aria-checked", String(policy.continuous));
      for (const radio of radios)
        radio.checked = radio.value === policy.site;
    }

    function startWhenVisible() {
      if (pendingStart && !document.hidden) {
        pendingStart = false;
        if (!current)
          start();
      }
    }

    function apply(continuous, site) {
      const siteChanged = policy.site !== site;
      if (!siteChanged && policy.continuous === continuous)
        return;
      policy.continuous = continuous;
      policy.site = site;
      draw();
      if (!siteChanged && site !== "default")
        return;
      pendingStart = site === "always" || (site === "default" && continuous);
      if (pendingStart)
        startWhenVisible();
      else
        restore();
    }

    async function save(setting, value) {
      error.hidden = true;
      draw();
      for (const control of [continuous, ...radios])
        control.disabled = true;
      try {
        const reply = await chrome.runtime.sendMessage({ kind: "shiyi-policy", setting, value });
        if (signal.aborted)
          return;
        if (!reply || reply.error || reply.denied) {
          error.textContent = reply?.denied ? msg("Denied") : msg("Permissions");
          error.hidden = false;
        } else {
          apply(reply.continuous, reply.site);
        }
      } catch {
        error.textContent = msg("Disconnected");
        error.hidden = false;
      } finally {
        for (const control of [continuous, ...radios])
          control.disabled = false;
      }
    }

    function changed(changes, area) {
      if (area !== "local" || (!changes.continuous && !changes[key]))
        return;
      apply(changes.continuous ? changes.continuous.newValue === true : policy.continuous,
        changes[key] ? changes[key].newValue ?? "default" : policy.site);
    }

    continuous.onclick = () => save("continuous", !policy.continuous);
    for (const radio of radios)
      radio.onchange = () => save("site", radio.value);
    chrome.storage.onChanged.addListener(changed);
    signal.addEventListener("abort", () => chrome.storage.onChanged.removeListener(changed), { once: true });
    document.addEventListener("visibilitychange", startWhenVisible, { signal });
    draw();
    return policy;
  }

  async function drawBadge(shadow, badge) {
    try {
      const canvas = shadow.getElementById("brand-icon");
      const bytes = Uint8Array.from(atob(badge), char => char.charCodeAt(0));
      const bitmap = await createImageBitmap(new Blob([bytes], { type: "image/png" }));
      try {
        canvas.getContext("2d").drawImage(bitmap, 0, 0, canvas.width, canvas.height);
        shadow.getElementById("fallback-icon").hidden = true;
        canvas.hidden = false;
      } finally {
        bitmap.close();
      }
    } catch {
      // The accessible text control works even when the optional artwork cannot be decoded.
    }
  }

  function watchConnection(element, signal) {
    const labels = {
      connecting: msg("Connecting"),
      connected: msg("Connected"),
      offline: msg("Offline"),
      missing: msg("Missing")
    };
    let port;
    let timer;
    function update(status) {
      element.dataset.status = status;
      element.textContent = labels[status] || labels.offline;
    }
    function connect() {
      if (signal.aborted)
        return;
      try {
        port = chrome.runtime.connect({ name: "shiyi-status" });
        port.onMessage.addListener(({ status }) => update(status));
        port.onDisconnect.addListener(() => {
          void chrome.runtime.lastError;
          if (!signal.aborted) {
            update("offline");
            timer = setTimeout(connect, 4000);
          }
        });
      } catch {
        update("offline");
      }
    }
    signal.addEventListener("abort", () => {
      clearTimeout(timer);
      port?.disconnect();
    }, { once: true });
    connect();
  }

  function setStatus(message, { busy = false, fraction, warning = false, retry = false } = {}) {
    if (fraction === undefined)
      view.status.textContent = message;
    view.notice.hidden = !warning;
    view.warning.textContent = warning ? message : "";
    view.retry.hidden = !retry;
    view.trigger.toggleAttribute("data-busy", busy);
    view.trigger.toggleAttribute("data-warning", warning);
  }

  function setToggle(translated) {
    const label = translated ? msg("Restore") : view.policy.site === "never" ? msg("Once") : msg("TranslatePage");
    view.toggle.textContent = label;
    view.toggle.setAttribute("aria-label", label);
    view.toggle.title = label;
  }

  function start() {
    const job = {
      abort: new AbortController(),
      source: view.source.value || null,
      target: view.target.value || null,
      sceneAware: view.sceneAware,
      originals: new WeakMap(),
      bilingual: view.bilingual.getAttribute("aria-checked") === "true",
      lines: new WeakMap(),
      dirty: new Set(),
      roots: new Set([document.body]),
      hasTranslations: false,
      cache: new Map(),
      busy: false,
      failed: false,
      timer: null
    };
    current = job;
    setToggle(true);
    setStatus(msg("Translating"), { busy: true });
    job.observer = new MutationObserver(records => {
      // Collect only the added or invalidated subtrees. Cap the queue while the model is busy.
      for (const { type, target, addedNodes, removedNodes } of records) {
        const parent = type === "characterData" ? target.parentElement : target;
        if (!parent || parent.closest(translationLine))
          continue;
        if (type === "characterData" && unchanged(job, target))
          continue;
        if (type === "childList" && [...addedNodes, ...removedNodes].every(node => node.matches?.(translationLine)))
          continue;
        if (job.bilingual)
          job.dirty.add(paragraphOf(parent));
        if (job.roots.has(document.body))
          continue;
        if (type === "childList") {
          for (const node of addedNodes)
            if (node.nodeType === Node.TEXT_NODE || node.nodeType === Node.ELEMENT_NODE)
              job.roots.add(node);
        } else {
          job.roots.add(target === document.documentElement ? document.body : target);
        }
        if (job.roots.size > 256) {
          job.roots.clear();
          job.roots.add(document.body);
        }
      }
      renderLines(job);
      if (job.roots.size)
        schedule(job);
    });
    job.observer.observe(document.documentElement, {
      subtree: true, childList: true, characterData: true, attributes: true,
      attributeFilter: ["class", "style", "hidden", "aria-hidden", "open", "translate", "contenteditable", "role"]
    });
    schedule(job, 0);
  }

  function restore() {
    const job = current;
    current = null;
    if (job) {
      clearTimeout(job.timer);
      job.observer.disconnect();
      job.abort.abort();
      if (job.bilingual) {
        removeLines(job);
      } else {
        for (const node of textNodes(document.documentElement)) {
          const entry = job.originals.get(node);
          if (entry && node.data === entry.translated && node.data !== entry.original)
            node.data = entry.original;
        }
      }
    }
    setToggle(false);
    setStatus(msg("Restore"));
  }

  function schedule(job, delay = 200) {
    if (current !== job || job.failed)
      return;
    if (!job.busy && job.timer === null)
      job.timer = setTimeout(() => run(job), delay);
  }

  async function run(job) {
    job.timer = null;
    job.busy = true;
    let port;
    try {
      const units = collect(job);
      if (units.length === 0) {
        if (job.hasTranslations)
          setStatus(msg("Done"));
        else
          setStatus(msg("Empty"), { warning: true });
        return;
      }

      port = chrome.runtime.connect({ name: "shiyi-translate" });
      for (let index = 0; index < units.length;) {
        const batch = [];
        let bytes = 0;
        while (index < units.length && batch.length < 10) {
          const unit = units[index];
          if (!unit.entries.some(isCurrent)) {
            index++;
            continue;
          }
          if (batch.length && (bytes + unit.bytes > batchBytes || unit.role !== batch[0].role ||
              unit.region !== batch[0].region))
            break;
          batch.push(unit);
          bytes += unit.bytes;
          index++;
        }
        if (!batch.length)
          break;

        const completed = index - batch.length;
        setStatus(`${msg("Translating")} · ${completed} / ${units.length}`, {
          busy: true, fraction: completed ? completed / units.length : undefined
        });
        const options = { port, source: job.source, target: job.target, signal: job.abort.signal,
          context: job.sceneAware ? pageContext(batch) : null };
        const translations = bytes > batchBytes
          ? [await translateLongText(batch[0].text, options)]
          : await request(batch.map(unit => unit.text), options);
        if (current !== job)
          return;

        batch.forEach(({ key, entries }, index) => {
          const translated = translations[index].trim();
          if (key.length + translated.length <= 4096) {
            if (job.cache.size >= 1024)
              job.cache.delete(job.cache.keys().next().value);
            job.cache.set(key, translated);
          }
          for (const entry of entries)
            replace(job, entry, translated);
        });
        renderLines(job);
      }
      setStatus(msg("Done"));
    } catch (error) {
      if (current === job) {
        job.failed = true;
        setStatus(error.message || msg("Failed"), { warning: true, retry: true });
      }
    } finally {
      port?.disconnect();
      job.busy = false;
      if (job.roots.size)
        schedule(job);
    }
  }

  function pageRole(parent) {
    if (parent.closest("[role=tab],[role=tablist]"))
      return "标签栏";
    if (parent.closest("button,[role=button]"))
      return "操作按钮";
    if (parent.closest("nav,[role=navigation],[role=menu],[role=menuitem]"))
      return "导航栏";
    if (parent.closest("h1,h2,h3,h4,h5,h6,[role=heading]"))
      return "标题";
    return "正文";
  }

  function pageContext(batch) {
    const first = batch[0];
    const last = batch[batch.length - 1];
    const labels = first.role === "正文" || first.role === "标题" ? [] : batch.map(unit => unit.text);
    const nearby = [first.before, ...labels, last.after].filter(Boolean).join(" | ");
    return {
      role: first.role,
      title: first.title,
      nearby: wellFormed(nearby.slice(0, 160))
    };
  }

  function* textNodes(root) {
    if (root.nodeType === Node.TEXT_NODE) {
      yield root;
      return;
    }
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    for (let node = walker.nextNode(); node; node = walker.nextNode())
      yield node;
  }

  function collect(job) {
    const roots = job.roots;
    job.roots = new Set();
    if (!document.body)
      return [];
    const title = job.sceneAware ? wellFormed(document.title.slice(0, 80)) : "";
    const visible = new WeakMap();
    const range = document.createRange();
    const nearby = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
    const groups = new Map();
    const cached = [];

    function boxOf(node) {
      const parent = node.parentElement;
      let box = visible.get(parent);
      if (box === undefined) {
        box = null;
        if (!parent.isContentEditable && !parent.closest(excluded)) {
          const style = getComputedStyle(parent);
          if (style.visibility !== "hidden" && style.visibility !== "collapse")
            box = parent.getBoundingClientRect();
        }
        visible.set(parent, box);
      }
      if (box && !box.width && !box.height) {
        range.selectNodeContents(node);
        box = range.getBoundingClientRect();
      }
      return box && (box.width || box.height) ? box : null;
    }

    function sourceText(node) {
      const previous = job.originals.get(node);
      if (previous && unchanged(job, node))
        return previous.original;
      job.originals.delete(node);
      return node.data;
    }

    // A new subtree can sit between already translated siblings. Use their original text.
    function neighbor(node, region, previous) {
      nearby.currentNode = node;
      for (let i = 0; i < 32; i++) {
        const other = previous ? nearby.previousNode() : nearby.nextNode();
        if (!other || (region && !region.contains(other)))
          break;
        const text = sourceText(other).trim();
        if (/\p{L}/u.test(text) && boxOf(other))
          return wellFormed(previous ? text.slice(-64) : text.slice(0, 64));
      }
      return "";
    }

    scan: for (const root of roots) {
      if (!root || !document.body.contains(root))
        continue;
      for (let parent = root.parentElement; parent; parent = parent.parentElement)
        if (roots.has(parent))
          continue scan;

      for (const node of textNodes(root)) {
        const original = sourceText(node);
        if (job.originals.has(node)) {
          if (job.bilingual)
            job.dirty.add(paragraphOf(node.parentElement));
          continue;
        }
        const raw = original.trim();
        if (!/\p{L}/u.test(raw) || /^(?:(?:https?:\/\/|www\.)\S+|[^\s@]+@[^\s@]+\.[^\s@]+)$/iu.test(raw))
          continue;
        const box = boxOf(node);
        if (!box)
          continue;
        const text = wellFormed(raw);
        const parent = node.parentElement;
        const role = job.sceneAware ? pageRole(parent) : "";
        const region = role === "标签栏" || role === "导航栏"
          ? parent.closest("nav,[role=navigation],[role=menu],[role=tablist]") : null;
        const priority = box.bottom > 0 && box.top < innerHeight ? 0 : 1;
        const before = job.sceneAware ? neighbor(node, region, true) : "";
        const after = job.sceneAware ? neighbor(node, region, false) : "";
        const key = job.sceneAware ? JSON.stringify([title, role, text, before, after]) : text;
        const entry = { node, parent, original };
        if (job.cache.has(key)) {
          cached.push([entry, job.cache.get(key)]);
          continue;
        }
        let unit = groups.get(key);
        if (!unit) {
          const bytes = encoder.encode(text.slice(0, batchBytes + 1)).length;
          unit = { key, title, role, region, text, bytes, before, after, entries: [], priority };
          groups.set(key, unit);
        }
        unit.priority = Math.min(unit.priority, priority);
        unit.entries.push(entry);
      }
    }
    // Finish all geometry reads before modifying text, even on cache hits.
    for (const [entry, translated] of cached)
      replace(job, entry, translated);
    renderLines(job);
    return [...groups.values()].sort((a, b) => a.priority - b.priority || (job.sceneAware ? a.role.localeCompare(b.role) : 0));
  }

  function isCurrent({ node, parent, original }) {
    return node.parentElement === parent && document.body?.contains(node) && node.data === original &&
      !parent.isContentEditable && !parent.closest(excluded);
  }

  function replace(job, entry, text) {
    if (!isCurrent(entry))
      return;
    const { node, original } = entry;
    const translated = original.match(/^\s*/)[0] + text + original.match(/\s*$/)[0];
    job.originals.set(node, { original, translated });
    job.hasTranslations = true;
    if (job.bilingual)
      job.dirty.add(paragraphOf(node.parentElement));
    else if (node.data !== translated)
      node.data = translated;
  }

  function unchanged(job, node) {
    const entry = job.originals.get(node);
    return entry && node.data === (job.bilingual ? entry.original : entry.translated);
  }

  function paragraphOf(parent) {
    return parent.closest(paragraph) || parent;
  }

  function removeLines(job) {
    for (const line of document.querySelectorAll(translationLine))
      if (job.lines.get(line.parentElement) === line)
        line.remove();
    job.lines = new WeakMap();
  }

  // Reuse completed translations, including those from earlier batches of a running job.
  function changeReadingMode(job, enabled) {
    if (!enabled)
      removeLines(job);
    for (const node of textNodes(document.body)) {
      if (!unchanged(job, node))
        continue;
      const entry = job.originals.get(node);
      const text = enabled ? entry.original : entry.translated;
      if (node.data !== text)
        node.data = text;
      if (enabled)
        job.dirty.add(paragraphOf(node.parentElement));
    }
    job.bilingual = enabled;
    renderLines(job);
  }

  // Group inline fragments in document order without moving links or replacing page elements.
  function renderLines(job) {
    for (const block of job.dirty) {
      if (!block.isConnected)
        continue;
      let line = job.lines.get(block);
      const parts = [];
      let changed = false;
      const walker = document.createTreeWalker(block, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT, {
        acceptNode(node) {
          if (node.nodeType === Node.TEXT_NODE)
            return NodeFilter.FILTER_ACCEPT;
          if (node.matches("code,br"))
            return NodeFilter.FILTER_ACCEPT;
          return node.matches(paragraph) || node.matches(excluded) || node.isContentEditable || node.hidden
            ? NodeFilter.FILTER_REJECT : NodeFilter.FILTER_SKIP;
        }
      });
      if (!block.closest(excluded) && !block.isContentEditable) {
        for (let node = walker.nextNode(); node; node = walker.nextNode()) {
          if (node.nodeType === Node.ELEMENT_NODE) {
            parts.push(node.localName === "br" ? "\n" : node.textContent);
            continue;
          }
          const entry = job.originals.get(node);
          if (entry && node.data === entry.original) {
            parts.push(entry.translated);
            changed ||= entry.translated !== entry.original;
          } else if (!/\p{L}/u.test(node.data) || /^(?:https?:\/\/|www\.)/i.test(node.data.trim())) {
            parts.push(node.data);
          }
        }
      }
      if (!changed) {
        line?.remove();
        job.lines.delete(block);
        continue;
      }
      if (!line) {
        line = document.createElement("span");
        line.setAttribute("data-shiyi-translation", "");
        line.setAttribute("translate", "no");
        line.setAttribute("dir", "auto");
        line.style.cssText = "display:block;margin:.25em 0 .45em;font:inherit;line-height:1.55;white-space:pre-line;" +
          "color:inherit;color:color-mix(in srgb,currentColor 50%,#5289d3);overflow-wrap:anywhere;user-select:text";
        job.lines.set(block, line);
      }
      const text = parts.join("").trim();
      if (line.textContent !== text)
        line.textContent = text;
      if (line !== block.lastChild)
        block.append(line);
    }
    job.dirty.clear();
  }

  async function translateLongText(text, options) {
    // Only split here at the native messaging limit. The desktop engine handles model chunks.
    let result = "";
    for (let start = 0; start < text.length;) {
      let end = Math.min(start + 12000, text.length);
      if (end < text.length) {
        if (/[\uDC00-\uDFFF]/.test(text[end]))
          end--;
        const tail = text.slice(start + 6000, end);
        let sentence = 0, word = 0;
        for (const match of tail.matchAll(/[。！？]|[.!?](?=\s)|\s/gu)) {
          if (/\s/.test(match[0]))
            word = match.index + 1;
          else
            sentence = match.index + 1;
        }
        end = start + 6000 + (sentence || word || tail.length);
      }
      const segment = text.slice(start, end);
      const content = segment.trim();
      if (content) {
        const [translation] = await request([content], options);
        result += segment.slice(0, segment.length - segment.trimStart().length) +
          translation.trim() + segment.slice(segment.trimEnd().length);
      } else {
        result += segment;
      }
      start = end;
    }
    return result;
  }

  async function request(texts, options) {
    for (let attempt = 0; ; attempt++) {
      try { return await requestBatch(texts, options); }
      catch (error) {
        if (error.code !== "busy" || attempt >= 24 || options.signal.aborted)
          throw error;
        await new Promise(resolve => setTimeout(resolve, Math.min(1500, 250 * (attempt + 1))));
      }
    }
  }

  async function requestBatch(texts, { port, source, target, signal, context }) {
    if (signal.aborted)
      throw new Error(msg("Restore"));
    return new Promise((resolve, reject) => {
      const abort = () => finish(new Error(msg("Restore")));
      function finish(error, result) {
        signal.removeEventListener("abort", abort);
        port.onMessage.removeListener(receive);
        port.onDisconnect.removeListener(disconnected);
        if (error)
          reject(error);
        else
          resolve(result);
      }
      function receive(reply) {
        if (Array.isArray(reply.translations) && reply.translations.length === texts.length &&
            reply.translations.every(text => typeof text === "string" && text.trim()))
          finish(null, reply.translations);
        else {
          const error = new Error(reply.code === "busy" ? msg("Busy") : reply.code === "offline" ? msg("OpenApp") :
            reply.code === "model" ? msg("DownloadFirst") : reply.error && !/[一-鿿]/u.test(reply.error) ? reply.error : msg("Failed"));
          error.code = reply.code;
          finish(error);
        }
      }
      function disconnected() {
        void chrome.runtime.lastError;
        finish(new Error(msg("Disconnected")));
      }
      port.onMessage.addListener(receive);
      port.onDisconnect.addListener(disconnected);
      signal.addEventListener("abort", abort, { once: true });
      try { port.postMessage({ texts, source, target, context }); }
      catch { disconnected(); }
    });
  }
  return globalThis.shiyiPageInstalled();
})();
