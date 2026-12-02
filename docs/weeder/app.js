import { createListStore, migrateLegacy } from "../shared/store.js";
import { setupInstall, haptic, isNativeShell, toast } from "../shared/ui.js";

const STORE_KEY = "monotask.weeder.v1";
migrateLegacy(STORE_KEY, "weeder");

const store = createListStore({
  key: STORE_KEY,
  listId: "weeder"
});

const listEl = document.getElementById("list");
const countEl = document.getElementById("count");
const clearBtn = document.getElementById("clearBtn");
const composer = document.getElementById("composer");
const input = document.getElementById("input");
const addBtn = document.getElementById("addBtn");
const installBtn = document.getElementById("installBtn");
const rowTemplate = document.getElementById("rowTemplate");

let undoSnapshot = null;
let undoCount = 0;
let undoTimer = null;
let scrollToBottom = false;
let editingId = null;
let pendingRender = false;
let lastTap = { id: null, time: 0 };
let suppressClickUntil = 0;
let pressTimer = null;
let pressRow = null;
let pressStart = null;

setupInstall(installBtn);

function formatDate(timestamp) {
  const date = new Date(timestamp);
  if (Number.isNaN(date.getTime())) return "";
  const pad = (value) => String(value).padStart(2, "0");
  return date.getFullYear() + "-" + pad(date.getMonth() + 1) + "-" + pad(date.getDate());
}

function createEmptyState() {
  const element = document.createElement("div");
  element.className = "empty-state";
  element.innerHTML = `
    <div class="empty-icon">
      <svg viewBox="0 0 24 24" aria-hidden="true">
        <path d="m5 12.5 4.2 4.2L19 7.3"></path>
      </svg>
    </div>
    <p class="empty-title">没有杂草</p>
    <p class="empty-hint">添加事项后，勾选完成项并一键清除。双击可改文字，长按可发送到快捷清单。</p>
  `;
  return element;
}

function countChecked(items) {
  return items.reduce((total, item) => total + (item.done ? 1 : 0), 0);
}

function updateAction(items) {
  if (undoSnapshot) {
    clearBtn.disabled = false;
    clearBtn.classList.add("undo");
    clearBtn.textContent = "已清除 " + undoCount + " 项 · 点此撤回";
    return;
  }

  const checked = countChecked(items);
  clearBtn.classList.remove("undo");
  clearBtn.disabled = checked === 0;
  clearBtn.textContent = checked ? "一键清除已勾选 · " + checked : "暂无已勾选项";
}

function render() {
  if (editingId) {
    pendingRender = true;
    return;
  }

  const previousScroll = listEl.scrollTop;
  const items = store.items;

  countEl.textContent = items.length + " 项";
  updateAction(items);
  listEl.textContent = "";

  if (!items.length) {
    listEl.appendChild(createEmptyState());
  } else {
    const fragment = document.createDocumentFragment();
    items.forEach((item) => {
      const row = rowTemplate.content.firstElementChild.cloneNode(true);
      row.dataset.id = item.id;
      row.classList.toggle("done", item.done);
      row.querySelector(".todo-text").textContent = item.text;
      row.querySelector(".todo-date").textContent = "——" + formatDate(item.createdAt);
      const toggle = row.querySelector('[data-action="toggle"]');
      toggle.setAttribute("aria-pressed", item.done ? "true" : "false");
      toggle.setAttribute("aria-label", item.done ? "标记未完成" : "标记完成");
      fragment.appendChild(row);
    });
    listEl.appendChild(fragment);
  }

  if (scrollToBottom) {
    scrollToBottom = false;
    requestAnimationFrame(() => {
      listEl.scrollTop = listEl.scrollHeight;
    });
  } else {
    listEl.scrollTop = previousScroll;
  }
}

function beginEdit(row, item) {
  if (editingId) return;
  const textEl = row.querySelector(".todo-text");
  if (!textEl) return;

  editingId = item.id;
  const editor = document.createElement("input");
  editor.type = "text";
  editor.className = "todo-text-input";
  editor.maxLength = 500;
  editor.value = item.text;
  editor.setAttribute("aria-label", "编辑待办内容");
  textEl.replaceWith(editor);
  row.classList.add("editing");
  haptic(8);

  requestAnimationFrame(() => {
    editor.focus({ preventScroll: true });
    editor.select();
  });

  let finished = false;
  const finish = (save) => {
    if (finished) return;
    finished = true;
    editingId = null;
    row.classList.remove("editing");
    const value = editor.value.trim();
    if (save && value && value !== item.text) {
      store.updateText(item.id, value);
    } else {
      render();
    }
    if (pendingRender) {
      pendingRender = false;
      render();
    }
  };

  editor.addEventListener("keydown", (event) => {
    if (event.key === "Enter") {
      event.preventDefault();
      finish(true);
    } else if (event.key === "Escape") {
      event.preventDefault();
      finish(false);
    }
  });
  editor.addEventListener("blur", () => finish(true));
}

function sendToQuick(item) {
  if (!window.AndroidShell || typeof window.AndroidShell.sendToQuick !== "function") {
    return "missing";
  }
  try {
    return String(window.AndroidShell.sendToQuick(item.text, item.createdAt, item.done));
  } catch {
    return "missing";
  }
}

function closeSheet(overlay) {
  overlay.classList.remove("show");
  window.setTimeout(() => overlay.remove(), 200);
}

function openSendSheet(id) {
  const item = store.items.find((entry) => entry.id === id);
  if (!item) return;

  const overlay = document.createElement("div");
  overlay.className = "sheet-overlay";
  overlay.innerHTML = `
    <section class="todo-sheet" role="dialog" aria-modal="true" aria-labelledby="sheetTitle">
      <p class="sheet-kicker" id="sheetTitle">待办操作</p>
      <p class="sheet-preview"></p>
      <button class="sheet-action" type="button" data-act="send">发送到快捷清单</button>
      <button class="sheet-action ghost" type="button" data-act="cancel">取消</button>
    </section>
  `;
  overlay.querySelector(".sheet-preview").textContent = item.text;
  document.body.appendChild(overlay);
  requestAnimationFrame(() => overlay.classList.add("show"));

  overlay.addEventListener("click", (event) => {
    if (event.target === overlay) closeSheet(overlay);
  });
  overlay.querySelector('[data-act="cancel"]').addEventListener("click", () => closeSheet(overlay));
  overlay.querySelector('[data-act="send"]').addEventListener("click", () => {
    const result = sendToQuick(item);
    closeSheet(overlay);
    if (result === "ok") {
      haptic(12);
      store.remove(id);
      toast("已发送到快捷清单");
    } else if (result === "full") {
      haptic(16);
      toast("快捷清单已满（5 项），仍留在除草器");
    } else {
      haptic(16);
      toast("未安装快捷清单");
    }
  });
}

function cancelUndo() {
  if (!undoSnapshot) return;
  undoSnapshot = null;
  undoCount = 0;
  window.clearTimeout(undoTimer);
  undoTimer = null;
}

function startUndoTimer() {
  window.clearTimeout(undoTimer);
  undoTimer = window.setTimeout(() => {
    undoSnapshot = null;
    undoCount = 0;
    undoTimer = null;
    updateAction(store.items);
  }, 6000);
}

function clearChecked() {
  const checked = countChecked(store.items);
  if (!checked) return;
  undoSnapshot = store.snapshot();
  undoCount = checked;
  haptic(12);
  store.clearDone();
  startUndoTimer();
}

function undoClear() {
  if (!undoSnapshot) return;
  const snapshot = undoSnapshot;
  cancelUndo();
  haptic(12);
  store.restore(snapshot);
}

store.subscribe(render);
render();
store.persistNow();

composer.addEventListener("submit", (event) => {
  event.preventDefault();
  const text = input.value.trim();
  if (!text) return;
  cancelUndo();
  scrollToBottom = true;
  const item = store.add(text);
  if (!item) {
    scrollToBottom = false;
    return;
  }
  input.value = "";
  haptic(8);
  input.focus({ preventScroll: true });
});

clearBtn.addEventListener("click", () => {
  if (undoSnapshot) undoClear();
  else clearChecked();
});

listEl.addEventListener("click", (event) => {
  if (Date.now() < suppressClickUntil) {
    event.preventDefault();
    return;
  }

  const actionEl = event.target.closest("[data-action]");
  if (actionEl) {
    const row = actionEl.closest(".todo-row");
    if (!row) return;
    const id = row.dataset.id;
    haptic(8);
    cancelUndo();

    if (actionEl.dataset.action === "toggle") {
      store.toggle(id);
    } else if (actionEl.dataset.action === "delete") {
      haptic(12);
      store.remove(id);
    }
    return;
  }

  const textEl = event.target.closest(".todo-text");
  if (!textEl) return;
  const row = textEl.closest(".todo-row");
  if (!row) return;

  const now = Date.now();
  const id = row.dataset.id;
  if (lastTap.id === id && now - lastTap.time < 360) {
    lastTap = { id: null, time: 0 };
    const item = store.items.find((entry) => entry.id === id);
    if (item) beginEdit(row, item);
  } else {
    lastTap = { id, time: now };
  }
});

listEl.addEventListener("pointerdown", (event) => {
  if (editingId) return;
  if (event.target.closest("[data-action]")) return;
  const row = event.target.closest(".todo-row");
  if (!row) return;

  pressRow = row;
  pressStart = { x: event.clientX, y: event.clientY };
  window.clearTimeout(pressTimer);
  pressTimer = window.setTimeout(() => {
    pressTimer = null;
    if (!pressRow) return;
    const id = pressRow.dataset.id;
    pressRow = null;
    suppressClickUntil = Date.now() + 700;
    haptic(18);
    openSendSheet(id);
  }, 500);
});

listEl.addEventListener("pointermove", (event) => {
  if (!pressRow || !pressStart) return;
  if (Math.abs(event.clientX - pressStart.x) > 10 || Math.abs(event.clientY - pressStart.y) > 10) {
    window.clearTimeout(pressTimer);
    pressTimer = null;
    pressRow = null;
  }
});

["pointerup", "pointercancel", "pointerleave"].forEach((name) => {
  listEl.addEventListener(name, () => {
    window.clearTimeout(pressTimer);
    pressTimer = null;
    pressRow = null;
  });
});

listEl.addEventListener("contextmenu", (event) => {
  if (event.target.closest(".todo-row")) event.preventDefault();
});

window.__reloadStore = () => {
  if (editingId) return;
  store.reload();
};

window.__onResume = () => {
  if (editingId) return;
  store.reload();
};

if ("serviceWorker" in navigator && !isNativeShell()) {
  window.addEventListener("load", () => {
    navigator.serviceWorker.register("./sw.js").catch(() => {});
  });
}
