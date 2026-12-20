"use strict";

// The scripts are classic deferred scripts so the page also works from file://.
const one = (selector, scope = document) => scope.querySelector(selector);
const all = (selector, scope = document) => [...scope.querySelectorAll(selector)];
const root = document.documentElement;
const clamp = (n, min, max) => Math.max(min, Math.min(n, max));
const changeIcon = (button, name) => one("use", button).setAttribute("href", `#i-${name}`);
const readPreference = key => {
  try { return localStorage.getItem(`sidg:${key}`); } catch { return null; }
};
const savePreference = (key, value) => {
  try { localStorage.setItem(`sidg:${key}`, value); } catch { /* Storage can be disabled. */ }
};
const systemMotion = matchMedia("(prefers-reduced-motion: reduce)");
const isPaused = () => root.hasAttribute("data-paused");

function setRange(input) {
  const fraction = (input.valueAsNumber - Number(input.min)) / (Number(input.max) - Number(input.min));
  input.style.setProperty("--fill", fraction * 100 + "%");
}
all('input[type="range"]').forEach(element => {
  setRange(element);
  element.addEventListener("input", () => setRange(element));
});

// Navigation and native in-page links. The underline tracks the visible chapter.
const header = one(".site-header");
const menu = one(".menu-toggle");
const navigation = all(".navbar nav a");
const sections = navigation.map(link => one(link.hash));
function openMenu(open) {
  header.classList.toggle("menu", open);
  menu.setAttribute("aria-expanded", String(open));
  changeIcon(menu, open ? "close" : "menu");
}
menu.addEventListener("click", () => openMenu(!header.classList.contains("menu")));
document.addEventListener("click", event => {
  if (header.classList.contains("menu") && !menu.contains(event.target)) openMenu(false);
});
document.addEventListener("keydown", event => {
  if (event.key === "Escape" && header.classList.contains("menu")) {
    openMenu(false);
    menu.focus();
  }
});
header.addEventListener("focusout", event => {
  if (event.relatedTarget && !header.contains(event.relatedTarget)) openMenu(false);
});

const hero = one(".hero");
const motion = one("#motion");

function setSiteTheme(light) {
  root.dataset.theme = light ? "light" : "dark";
  one('meta[name="theme-color"]').content = light ? "#f7f8f9" : "#232629";
  all("[data-site-theme]").forEach(button => {
    const target = light ? "Тёмная тема" : "Светлая тема";
    button.title = target;
    button.setAttribute("aria-label", target);
  });
  document.dispatchEvent(new CustomEvent("site-theme", { detail: { light } }));
}
setSiteTheme(readPreference("theme") === "light");
all("[data-site-theme]").forEach(button => button.addEventListener("click", () => {
  setSiteTheme(root.dataset.theme !== "light");
  savePreference("theme", root.dataset.theme);
}));

let previousSection = -1;
let scrollFrame;
function updateScroll() {
  scrollFrame = 0;
  const y = window.scrollY;
  const h = window.innerHeight;
  const index = Math.max(0, sections.findLastIndex(section => section.getBoundingClientRect().top <= h * .32));
  if (index !== previousSection) {
    navigation.forEach((link, i) => {
      if (i === index) link.setAttribute("aria-current", "location");
      else link.removeAttribute("aria-current");
    });
    previousSection = index;
  }
  if (y < hero.offsetHeight + 100 || isPaused()) {
    const distance = isPaused() ? 0 : Math.max(0, y);
    hero.style.setProperty("--sky-y", `${distance * .22}px`);
  }
}
const requestScroll = () => {
  if (!scrollFrame) scrollFrame = requestAnimationFrame(updateScroll);
};
window.addEventListener("scroll", requestScroll, { passive: true });
window.addEventListener("resize", requestScroll);
window.addEventListener("load", requestScroll);
new ResizeObserver(requestScroll).observe(document.body);

// Only animate a reveal when it enters the viewport. Keyboard navigation reveals
// focusable controls immediately, even during a long scroll.
const reveals = all("[data-reveal]");
const entrance = new IntersectionObserver(entries => {
  for (const { target, isIntersecting } of entries) {
    if (!isIntersecting) continue;
    target.classList.add("arrived");
    entrance.unobserve(target);
  }
}, { rootMargin: "0px 0px -3% 0px" });
reveals.forEach(el => {
  const order = [...el.parentElement.children].indexOf(el);
  el.style.setProperty("--wait", `${(order % 3) * 65}ms`);
  entrance.observe(el);
});
root.classList.add("js");

// A low density star field is redrawn only while the hero is in view.
const canvas = one(".stars");
const ctx = canvas.getContext("2d");
let width, height, stars = [];
let heroInView = true;
let frame, lastSky = 0;
let x = 0, y = 0, tx = 0, ty = 0;

function fitCanvas() {
  if (!ctx) return;
  width = canvas.clientWidth;
  height = canvas.clientHeight;
  const dpr = Math.min(window.devicePixelRatio || 1, 2);
  canvas.width = Math.round(width * dpr);
  canvas.height = Math.round(height * dpr);
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  const count = Math.min(670, width * height / 2660);
  stars = Array.from({ length: count }, () => ({
    u: Math.random(), v: Math.random() * .48,
    r: .32 + Math.random() ** 3 * 1.07,
    phase: Math.random() * Math.PI * 2,
    depth: .4 + Math.random() * .6,
    speed: Math.random() * .00094 + .0006
  }));
  drawStars(0);
}

function drawStars(t) {
  if (!ctx) return;
  ctx.clearRect(0, 0, width, height);
  ctx.fillStyle = "#d2faff";
  for (const s of stars) {
    const quiet = Math.abs(s.u - .5) < .2 ? .35 : 1;
    ctx.globalAlpha = (.38 + .3 * Math.cos(t * s.speed + s.phase)) * quiet;
    const px = ((s.u + t * s.depth * .0000035) % 1) * width + 12 * x * s.depth;
    const py = s.v * height + 9 * y * s.depth + 7 * Math.cos(t * s.speed * .48 + s.phase);
    ctx.beginPath();
    ctx.arc(px, py, s.r, 0, Math.PI * 2);
    ctx.fill();
  }
  ctx.globalAlpha = 1;
}
function pan() {
  hero.style.setProperty("--pan-x", `${x * 9}px`);
  hero.style.setProperty("--pan-y", `${y * 8}px`);
}
function paint(t) {
  frame = 0;
  if (document.hidden || isPaused() || !heroInView || one("dialog[open]")) return;
  if (Math.abs(x - tx) + Math.abs(y - ty) > .001) {
    x += (tx - x) * .09;
    y += (ty - y) * .09;
    pan();
  }
  if (t - lastSky > 45) {
    drawStars(t);
    lastSky = t;
  }
  frame = requestAnimationFrame(paint);
}
function wake() {
  if (!frame && !isPaused() && !document.hidden && heroInView) frame = requestAnimationFrame(paint);
}
hero.addEventListener("pointermove", event => {
  if (event.pointerType === "touch" || isPaused()) return;
  tx = event.clientX / window.innerWidth * 2 - 1;
  ty = event.clientY / window.innerHeight * 2 - 1;
}, { passive: true });
hero.addEventListener("pointerleave", () => { tx = ty = 0; });
new ResizeObserver(fitCanvas).observe(canvas);
new IntersectionObserver(([entry]) => {
  heroInView = entry.isIntersecting;
  hero.classList.toggle("asleep", !heroInView);
  wake();
}).observe(hero);
document.addEventListener("visibilitychange", wake);
document.addEventListener("close", wake, true);

function setPaused(paused) {
  root.toggleAttribute("data-paused", paused);
  motion.checked = !paused;
  if (paused) {
    tx = x = ty = y = 0;
    pan();
    drawStars(0);
  } else wake();
  document.dispatchEvent(new Event("site-motion"));
  updateScroll();
}
const motionPref = readPreference("motion");
setPaused(motionPref === "paused" || (motionPref !== "on" && systemMotion.matches));
systemMotion.addEventListener("change", e => setPaused(e.matches));
motion.addEventListener("change", () => {
  setPaused(!motion.checked);
  savePreference("motion", isPaused() ? "paused" : "on");
});
