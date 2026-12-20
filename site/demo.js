"use strict";

// The exported keys and enum names match Sidg.Breeze.Wpf.Theming.BreezeConfig.
const config = {
  Theme: root.dataset.theme === "light" ? "Light" : "Dark",
  AccentHex: "#3DAEE9",
  ButtonsSide: "Left",
  WobblyWindows: true,
  WobblyIntensity: .85,
  WindowAnimations: true,
  FontScale: 1,
  AnimationSpeed: 1,
  RespectSystemAnimations: true
};
const desktop = one("#desktop");
const box = one("#app-window");
const frameContent = one(".window-inner");
const windowBody = one(".window-body");
const drag = one(".drag");
const restore = one("#restore");
const preview = one("#config-preview");
const widget = one("#demo");
const appStrength = one("#app-intensity");
const comparison = one("#comparison");
const configText = () => JSON.stringify(config, null, 2);
const refreshConfig = () => { preview.textContent = configText(); };
const statusText = one("#status");

all("[data-config]").forEach(button => button.addEventListener("click", () => {
  const blob = new Blob([configText()], { type: "application/json" });
  const a = document.createElement("a");
  a.href = URL.createObjectURL(blob);
  a.download = "kdeglobals.json";
  a.click();
  setTimeout(() => URL.revokeObjectURL(a.href), 3000);
}));

const customColor = one("#custom-color");
const colors = [
  ["#3DAEE9", "Голубой"], ["#1CDC9A", "Мятный"], ["#9B59B6", "Фиолетовый"],
  ["#DA4453", "Красный"], ["#F67400", "Оранжевый"], ["#27AE60", "Зелёный"],
  ["#E93D58", "Розовый"], ["#6C8EBF", "Серо-голубой"]
];
function setAccent(hex) {
  hex = hex.toUpperCase();
  config.AccentHex = hex;
  root.style.setProperty("--accent", hex);
  // Relative luminance calculation from BreezeColorUtils.ContrastText.
  const [r, g, b] = hex.slice(1).match(/../g).map(pair => {
    const v = parseInt(pair, 16) / 255;
    return v <= .03928 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4;
  });
  const luma = .2126 * r + .7152 * g + .0722 * b;
  root.style.setProperty("--accent-ink", luma > .45 ? "#16191c" : "#fff");
  all("[data-paint]").forEach(btn => btn.setAttribute("aria-pressed", String(btn.dataset.paint === hex)));
  all(".accent-readout").forEach(node => { node.textContent = hex; });
  customColor.value = hex;
  refreshConfig();
}
all("[data-swatches]").forEach(group => {
  colors.forEach(([value, label]) => {
    const btn = document.createElement("button");
    btn.title = `${label} · ${value}`;
    btn.setAttribute("aria-label", label);
    btn.dataset.paint = value;
    btn.style.setProperty("--paint", value);
    btn.addEventListener("click", () => {
      setAccent(value);
      statusText.textContent = `Акцент: ${value}`;
    });
    group.append(btn);
  });
});
setAccent(config.AccentHex);
customColor.addEventListener("input", () => setAccent(customColor.value));
function compareThemes(animate) {
  const frame = one(".compare");
  frame.classList.toggle("sliding", animate);
  frame.style.setProperty("--divide", comparison.value + "%");
  all("[data-compare]").forEach(btn => btn.setAttribute("aria-pressed", String(btn.dataset.compare === comparison.value)));
  comparison.setAttribute("aria-valuetext", `${comparison.value}% светлой темы`);
}
comparison.addEventListener("input", () => compareThemes(false));
all("[data-compare]").forEach(btn => btn.addEventListener("click", () => {
  comparison.value = btn.dataset.compare;
  compareThemes(true);
}));

function setAppTheme(light) {
  config.Theme = light ? "Light" : "Dark";
  box.classList.toggle("light-ui", light);
  one("#app-theme").value = config.Theme;
  refreshConfig();
}
setAppTheme(config.Theme === "Light");
document.addEventListener("site-theme", e => setAppTheme(e.detail.light));
one("#app-theme").addEventListener("change", e => {
  setAppTheme(e.target.value === "Light");
  statusText.textContent = "Тема: Breeze " + config.Theme;
});
one("#app-side").addEventListener("change", e => {
  config.ButtonsSide = e.target.value;
  box.classList.toggle("side-left", config.ButtonsSide === "Left");
  refreshConfig();
});
one("#app-animation").addEventListener("change", e => {
  config.WindowAnimations = e.target.checked;
  box.classList.toggle("no-animation", !e.target.checked);
  refreshConfig();
});
one("#app-wobble").addEventListener("change", e => {
  config.WobblyWindows = e.target.checked;
  appStrength.disabled = !config.WobblyWindows;
  if (!config.WobblyWindows) settle();
  refreshConfig();
});
appStrength.addEventListener("input", () => {
  config.WobblyIntensity = appStrength.valueAsNumber / 100;
  one("#intensity-label").textContent = `${appStrength.value}%`;
  refreshConfig();
});
const navSearch = one("#nav-search");
const keywords = {appearance:"тема акцент цвет эффекты окно wobbly",controls:"spinbox slider switch",navigation:"история страницы",config:"json настройки"};
function filterNav() {
  const query = navSearch.value.trim().toLowerCase();
  for (const btn of all("[data-view]")) {
    btn.hidden = !`${btn.title.toLowerCase()} ${keywords[btn.dataset.view]}`.includes(query);
  }
  one("#empty-nav").hidden = !!one("[data-view]:not([hidden])");
}
navSearch.addEventListener("input", filterNav);
navSearch.addEventListener("keydown", e => {
  if (e.key === "Enter") one("[data-view]:not([hidden])")?.click();
});
const valueControl = one("#demo-value");
const sliderControl = one("#demo-slider");
function linkValues(n) {
  const v = clamp(Number(n), 0, 100);
  valueControl.value = sliderControl.value = one("#demo-progress").value = v;
  setRange(sliderControl);
}
valueControl.addEventListener("change", () => linkValues(valueControl.value));
sliderControl.addEventListener("input", () => linkValues(sliderControl.value));
let depth = 1;
function showDepth(level) {
  const direction = level > depth ? 1 : -1;
  depth = Math.max(1, level);
  one("#depth").textContent = `Уровень ${depth}`;
  one("#app-back").hidden = depth === 1;
  if (!isPaused()) one('[data-page="navigation"] .form-card').animate([
    { opacity: .2, transform: `translateX(${direction * 28}px)` }, { opacity: 1, transform: "none" }
  ], { duration: 220, easing: "ease-out" });
}
one("#app-back").onclick = () => showDepth(depth - 1);
one("#app-next").onclick = () => showDepth(depth + 1);
desktop.addEventListener("keydown", e => {
  if (e.ctrlKey && e.key.toLowerCase() === "f" && navSearch.offsetWidth) {
    e.preventDefault();
    navSearch.focus();
  } else if (e.key === "Escape" && navSearch.value) {
    e.preventDefault();
    navSearch.value = "";
    filterNav();
  } else if (e.altKey && e.key === "ArrowLeft" && !one('[data-page="navigation"]').hidden) {
    e.preventDefault();
    showDepth(depth - 1);
  }
});
all("[data-view]").forEach(button => button.addEventListener("click", () => {
  one("#subtitle").textContent = " — " + button.title;
  if (button.dataset.view === "navigation") showDepth(1);
  all("[data-view]").forEach(item => item.setAttribute("aria-pressed", String(item === button)));
  all("[data-page]").forEach(page => { page.hidden = page.dataset.page !== button.dataset.view; });
  one(".window-page").scrollTop = 0;
}));

// Web equivalent of WobblyController: skew, offset and compression use
// independent damped springs. Only an impulse starts the render loop.
const spring = multiplier => ({ value: 0, velocity: 0, multiplier });
const sx = spring(1), sy = spring(1), ox = spring(1.05), oy = spring(1.05), squeeze = spring(1.1);
const springs = [sx, sy, ox, oy, squeeze];
let springFrame = 0;
let lastUpdate = 0;
let deltaX = 0, deltaY = 0;

function settle() {
  if (springFrame) cancelAnimationFrame(springFrame);
  springFrame = deltaX = deltaY = 0;
  springs.forEach(s => { s.velocity = s.value = 0; });
  frameContent.style.transform = "";
  windowBody.style.transform = "";
}
function addImpulse(dx, dy, test) {
  const k = config.WobblyIntensity;
  const kick = (s, velocity, limit) => {
    s.velocity = clamp(s.velocity + velocity * k, -limit, limit);
  };
  kick(sx, -dx * (test ? 2.4 : 2.2), test ? 140 : 130);
  kick(sy, -dy * (test ? 1.4 : 1.3), test ? 100 : 90);
  kick(ox, -dx * (test ? 4.2 : 3.8), test ? 260 : 240);
  kick(oy, -dy * (test ? 3.8 : 3.2), test ? 220 : 200);
  const compression = (Math.abs(dx) - Math.abs(dy)) * (test ? .045 : .035);
  kick(squeeze, compression + (test ? Math.hypot(dx, dy) * .004 : 0), test ? 1.6 : 1.2);
}
function renderSpring(time) {
  const dt = clamp((time - lastUpdate) / 1000, .001, .033);
  lastUpdate = time;
  if (deltaX || deltaY) {
    addImpulse(clamp(deltaX, -60, 60), clamp(deltaY, -60, 60), false);
    deltaX = deltaY = 0;
  }
  for (const s of springs) {
    s.velocity -= (240 * s.value + 14.5 * s.velocity) * s.multiplier * dt;
    s.value += s.velocity * dt;
  }
  sx.value = clamp(sx.value, -5.5, 5.5);
  sy.value = clamp(sy.value, -3.5, 3.5);
  ox.value = clamp(ox.value, -14, 14);
  oy.value = clamp(oy.value, -11, 11);
  squeeze.value = clamp(squeeze.value, -.045, .045);
  const energy = springs.reduce((sum, s) => sum +
    (Math.abs(s.value) + Math.abs(s.velocity) * .02) * (s === squeeze ? 20 : 1), 0);
  if (energy < .015 || isPaused()) return settle();
  frameContent.style.transform = `translate(${ox.value * .55}px, ${oy.value * .55}px)
    scale(${1 + squeeze.value}, ${1 - squeeze.value * .85}) skew(${sx.value}deg, ${sy.value}deg)`;
  windowBody.style.transform = `translate(${ox.value * .65}px, ${oy.value * .65}px)`;
  springFrame = requestAnimationFrame(renderSpring);
}
function excite() {
  if (springFrame || isPaused()) return;
  lastUpdate = performance.now();
  springFrame = requestAnimationFrame(renderSpring);
}

let px = 0, py = 0, grab = null;
function moveWindow(x, y, wobble = true) {
  const mx = Math.max(0, (desktop.clientWidth - box.offsetWidth) / 2 - 6);
  const my = Math.max(0, (desktop.clientHeight - box.offsetHeight) / 2 - 6);
  x = clamp(x, -mx, mx);
  y = clamp(y, -my, my);
  if (wobble && config.WobblyWindows && !isPaused()) {
    deltaX += x - px;
    deltaY += y - py;
    excite();
  }
  px = x;
  py = y;
  box.style.setProperty("--dx", `${x}px`);
  box.style.setProperty("--dy", `${y}px`);
}
const maximized = () => box.classList.contains("maximized");
drag.addEventListener("pointerdown", event => {
  if (!event.isPrimary || event.button !== 0 || maximized()) return;
  drag.setPointerCapture(event.pointerId);
  grab = { left: event.clientX - px, top: event.clientY - py, id: event.pointerId };
  box.classList.add("is-dragging");
});
drag.addEventListener("pointermove", event => {
  if (!grab || grab.id !== event.pointerId) return;
  moveWindow(event.clientX - grab.left, event.clientY - grab.top);
});
drag.addEventListener("lostpointercapture", () => {
  grab = null;
  box.classList.remove("is-dragging");
});
drag.addEventListener("keydown", event => {
  if (maximized()) return;
  const arrows = { ArrowLeft: [-26, 0], ArrowRight: [26, 0], ArrowUp: [0, -26], ArrowDown: [0, 26] };
  if (Object.hasOwn(arrows, event.key)) {
    event.preventDefault();
    const [dx, dy] = arrows[event.key];
    moveWindow(px + dx, py + dy);
  }
});
function maximize(on) {
  settle();
  box.classList.toggle("maximized", on);
  one('[data-win="max"]').setAttribute("aria-label", on ? "Восстановить размер" : "Развернуть окно");
}
function resetWindow() {
  maximize(false);
  box.inert = false;
  restore.hidden = true;
  box.classList.remove("closed", "minimized");
  moveWindow(0, 0, false);
}
function testWobble() {
  if (isPaused()) return;
  if (box.inert || maximized()) resetWindow();
  addImpulse(42, -18, true);
  excite();
}
one('[data-win="max"]').addEventListener("click", () => maximize(!maximized()));
drag.addEventListener("dblclick", () => maximize(!maximized()));
all('[data-win="close"],[data-win="min"]').forEach(button => button.addEventListener("click", () => {
  const close = button.dataset.win === "close";
  settle();
  box.classList.add(close ? "closed" : "minimized");
  box.inert = true;
  restore.hidden = false;
  one("span", restore).textContent = close ? "Открыть окно" : "Восстановить окно";
  restore.focus({ preventScroll: true });
}));
restore.addEventListener("click", () => {
  if (box.classList.contains("closed")) resetWindow();
  box.inert = false;
  box.classList.remove("minimized");
  restore.hidden = true;
  drag.focus({ preventScroll: true });
});
all("[data-shake]").forEach(button => button.addEventListener("click", testWobble));
all("[data-reset]").forEach(button => button.addEventListener("click", resetWindow));
one("#app-reset").addEventListener("click", () => {
  resetWindow();
  setAccent("#3DAEE9");
  setAppTheme(false);
  one("#app-side").value = "Left";
  one("#app-wobble").checked = one("#app-animation").checked = true;
  for (const id of ["#app-side", "#app-wobble", "#app-animation"]) one(id).dispatchEvent(new Event("change"));
  appStrength.value = "85";
  appStrength.dispatchEvent(new Event("input"));
  statusText.textContent = "Настройки оформления сброшены";
});
function updateMotion() {
  settle();
  one("[data-shake]").disabled = isPaused();
  one("[data-shake]").title = isPaused() ? "Включите анимации вверху страницы" : "Тест Wobbly Windows";
}
new ResizeObserver(() => {
  one("#dimensions").textContent = `Размер окна: ${box.offsetWidth} × ${box.offsetHeight} пикселей`;
}).observe(box);
new ResizeObserver(() => moveWindow(px, py, false)).observe(desktop);
document.addEventListener("site-motion", updateMotion);
updateMotion();

// Reuse the same playground in the expanded dialog, without losing its state.
let launchButton;
all("[data-launch-demo]").forEach(button => button.addEventListener("click", () => {
  launchButton = button;
  one("#full-desktop").append(desktop);
  widget.showModal();
  resetWindow();
  if (!isPaused()) addImpulse(24, -10, true);
  excite();
}));
widget.addEventListener("close", () => {
  one("#desktop-host").append(desktop);
  resetWindow();
  launchButton?.focus({ preventScroll: true });
});
