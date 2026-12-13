import { r as u, j as s } from "./react-vendor-D7YDiBbi.js";
import { R, T as v, P as N, C } from "./ui-vendor-UYevF8mE.js";
const d = {
  0: { label: "İptal", icon: "fa-ban", bg: "bg-neutral-subtle", fg: "text-text-secondary", dot: "bg-neutral-400" },
  1: { label: "Yapılacak", icon: "fa-clock", bg: "bg-neutral-subtle", fg: "text-text-secondary", dot: "bg-neutral-400" },
  2: { label: "Sürüyor", icon: "fa-spinner", bg: "bg-warning-subtle", fg: "text-warning", dot: "bg-warning" },
  3: { label: "Testte", icon: "fa-flask", bg: "bg-primary-subtle", fg: "text-primary", dot: "bg-primary" },
  4: { label: "Tamamlandı", icon: "fa-circle-check", bg: "bg-success-subtle", fg: "text-success", dot: "bg-success" }
}, h = {
  1: { label: "Düşük", icon: "fa-arrow-down", bg: "bg-neutral-subtle", fg: "text-text-secondary" },
  2: { label: "Orta", icon: "fa-minus", bg: "bg-warning-subtle", fg: "text-warning" },
  3: { label: "Yüksek", icon: "fa-arrow-up", bg: "bg-negative-subtle", fg: "text-negative" },
  4: { label: "Kritik", icon: "fa-flag", bg: "bg-negative-subtle", fg: "text-negative" }
}, I = [1, 2, 3, 4], Q = [1, 2, 3, 4], M = (e) => d[e] ?? d[1], B = {
  primary: "bg-primary",
  info: "bg-primary",
  success: "bg-success",
  warning: "bg-warning",
  danger: "bg-negative",
  secondary: "bg-neutral-400",
  dark: "bg-neutral-400"
};
function q(e) {
  return e != null && e.length ? e.slice().sort((t, r) => t.order - r.order).map((t) => ({
    key: t.id,
    status: t.statusValue ?? 2,
    boardColumnId: t.isSystem ? null : t.id,
    label: t.name,
    dot: t.isSystem ? M(t.statusValue).dot : B[t.colorClass] ?? "bg-primary"
  })) : I.map((t) => ({
    key: `s${t}`,
    status: t,
    boardColumnId: null,
    label: d[t].label,
    dot: d[t].dot
  }));
}
function J(e, t, r) {
  return t === 0 ? null : r && e.find((a) => a.boardColumnId === r) || e.find((a) => !a.boardColumnId && a.status === t) || null;
}
const X = (e) => h[e] ?? h[2];
function Z(e) {
  if (!e) return "—";
  const t = String(e).trim().split(/\s+/).filter(Boolean);
  return t.length ? (t.length > 1 ? t[0][0] + t[t.length - 1][0] : t[0].slice(0, 2)).toUpperCase() : "—";
}
function tt(e) {
  return e ? "var(--apya-brand-500)" : "var(--apya-neutral-500)";
}
function et(e, t = []) {
  const r = t.length, a = t.filter((i) => i.isDone).length, o = e === 4;
  return {
    percent: o ? 100 : r ? Math.round(a / r * 100) : 0,
    note: o && !r ? d[4].label : `${a}/${r} madde`
  };
}
function rt(e, t = /* @__PURE__ */ new Date(), r = null) {
  if (!e || r === 4 || r === 0) return { tone: "text-text-tertiary", hint: "" };
  const a = new Date(e);
  if (Number.isNaN(a.getTime())) return { tone: "text-text-tertiary", hint: "" };
  const o = Math.ceil((a.setHours(0, 0, 0, 0) - new Date(t).setHours(0, 0, 0, 0)) / 864e5);
  return o < 0 ? { tone: "text-negative", hint: `${Math.abs(o)} gün gecikti` } : o === 0 ? { tone: "text-warning", hint: "Bugün" } : o <= 3 ? { tone: "text-warning", hint: `${o} gün kaldı` } : { tone: "text-text-tertiary", hint: `${o} gün kaldı` };
}
function H(e) {
  return (e == null ? void 0 : e.closest('[role="dialog"]')) ?? void 0;
}
const P = /* @__PURE__ */ new Set([
  "SCRIPT",
  "STYLE",
  "IFRAME",
  "FRAME",
  "FRAMESET",
  "OBJECT",
  "EMBED",
  "APPLET",
  "LINK",
  "META",
  "BASE",
  "SVG",
  "MATH",
  "FORM",
  "INPUT",
  "BUTTON",
  "TEXTAREA",
  "SELECT",
  "OPTION",
  "TEMPLATE",
  "NOSCRIPT",
  "AUDIO",
  "VIDEO",
  "SOURCE",
  "TRACK",
  "CANVAS",
  "PORTAL"
]), D = /* @__PURE__ */ new Set([
  "P",
  "BR",
  "DIV",
  "SPAN",
  "B",
  "STRONG",
  "I",
  "EM",
  "U",
  "S",
  "STRIKE",
  "DEL",
  "INS",
  "SUB",
  "SUP",
  "MARK",
  "SMALL",
  "FONT",
  "H1",
  "H2",
  "H3",
  "H4",
  "H5",
  "H6",
  "UL",
  "OL",
  "LI",
  "BLOCKQUOTE",
  "PRE",
  "CODE",
  "HR",
  "TABLE",
  "THEAD",
  "TBODY",
  "TFOOT",
  "TR",
  "TH",
  "TD",
  "CAPTION",
  "A",
  "IMG"
]), y = {
  "*": ["class", "title", "style"],
  A: ["href", "target", "rel"],
  IMG: ["src", "alt", "width", "height"],
  TD: ["colspan", "rowspan"],
  TH: ["colspan", "rowspan"],
  FONT: ["color"],
  OL: ["start"]
}, j = /* @__PURE__ */ new Set([
  "color",
  "background-color",
  "text-align",
  "font-weight",
  "font-style",
  "text-decoration"
]), U = /^(https?:|mailto:|tel:|#|\/(?!\/))/i, _ = /^(https?:|data:image\/(png|jpe?g|gif|webp);base64,|\/(?!\/))/i;
function F(e) {
  return String(e).split(";").map((t) => t.trim()).filter(Boolean).filter((t) => {
    const r = t.indexOf(":");
    if (r < 0) return !1;
    const a = t.slice(0, r).trim().toLowerCase(), o = t.slice(r + 1).toLowerCase();
    return j.has(a) && !/url\(|expression|javascript:|@import/.test(o);
  }).join("; ");
}
function K(e) {
  const t = /* @__PURE__ */ new Set([...y["*"], ...y[e.tagName] || []]);
  for (const r of [...e.attributes]) {
    const a = r.name.toLowerCase(), o = r.value.trim();
    if (!t.has(a) || a.startsWith("on")) {
      e.removeAttribute(r.name);
      continue;
    }
    if (a === "href" && !U.test(o)) {
      e.removeAttribute(r.name);
      continue;
    }
    if (a === "src" && !_.test(o)) {
      e.removeAttribute(r.name);
      continue;
    }
    if (a === "style") {
      const i = F(o);
      i ? e.setAttribute("style", i) : e.removeAttribute("style");
    }
  }
  e.tagName === "A" && e.getAttribute("target") && (e.setAttribute("target", "_blank"), e.setAttribute("rel", "noopener noreferrer"));
}
function E(e) {
  for (const t of [...e.childNodes]) {
    if (t.nodeType === 8) {
      t.remove();
      continue;
    }
    if (t.nodeType !== 1)
      continue;
    const r = t.tagName.toUpperCase();
    if (P.has(r)) {
      t.remove();
      continue;
    }
    if (E(t), !D.has(r)) {
      t.replaceWith(...t.childNodes);
      continue;
    }
    K(t);
  }
}
function $(e) {
  if (!e) return "";
  const t = new DOMParser().parseFromString(`<body>${e}</body>`, "text/html");
  return E(t.body), t.body.innerHTML;
}
const G = [
  { icon: "fa-bold", title: "Kalın (Ctrl+B)", cmd: "bold" },
  { icon: "fa-italic", title: "İtalik (Ctrl+I)", cmd: "italic" },
  { icon: "fa-underline", title: "Altı çizili", cmd: "underline" },
  { icon: "fa-strikethrough", title: "Üstü çizili", cmd: "strikeThrough" },
  { icon: "fa-list-ul", title: "Madde listesi", cmd: "insertUnorderedList", gap: !0 },
  { icon: "fa-list-ol", title: "Numaralı liste", cmd: "insertOrderedList" },
  { icon: "fa-heading", title: "Başlık", cmd: "formatBlock", arg: "H3", gap: !0 },
  { icon: "fa-quote-left", title: "Alıntı", cmd: "formatBlock", arg: "BLOCKQUOTE" },
  { icon: "fa-code", title: "Kod", cmd: "formatBlock", arg: "PRE" },
  /* "Görsel ekle" görsel eklemiyordu ("görsel yer tutucu" kutusu basıyordu), "Kişi bahset"
     seçicisiz olarak kullanıcının KENDİ adını yazıyordu (QA-32). İkisi de kalktı; görseller
     Dosyalar sekmesinde, kişi bahsetme seçici + bildirimle P-09'da. Eski içerikteki
     apya-rte-mention / apya-rte-imgph işaretleri temizleyicide durur, bozulmaz. */
  { icon: "fa-link", title: "Bağlantı ekle", cmd: "link", gap: !0 },
  { icon: "fa-table-cells", title: "Tablo ekle", cmd: "table" },
  { icon: "fa-eraser", title: "Biçimi temizle", cmd: "removeFormat", gap: !0 }
], V = '<table class="apya-rte-table"><tr><th>Kolon 1</th><th>Kolon 2</th></tr><tr><td>Değer</td><td>Değer</td></tr></table><p><br></p>';
function z(e) {
  return e ? /<[a-z][\s\S]*>/i.test(e) ? $(e) : `<p>${e.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/\n/g, "<br>")}</p>` : "";
}
function nt({ value: e, onChange: t, placeholder: r, readOnly: a = !1, ariaLabel: o = "Görev açıklaması" }) {
  const i = u.useRef(null), A = u.useRef(z(e)), [S, g] = u.useState(!1), [b, p] = u.useState("https://"), m = u.useRef(null), f = (n, l) => {
    var c, T;
    (c = i.current) == null || c.focus();
    try {
      document.execCommand(n, !1, l);
    } catch {
    }
    t == null || t(((T = i.current) == null ? void 0 : T.innerHTML) ?? "");
  }, k = () => {
    const n = window.getSelection();
    m.current = n && n.rangeCount ? n.getRangeAt(0).cloneRange() : null;
  }, w = () => {
    const n = m.current;
    if (!n) return;
    const l = window.getSelection();
    l.removeAllRanges(), l.addRange(n);
  }, x = () => {
    var l;
    const n = b.trim();
    g(!1), !(!n || n === "https://") && ((l = i.current) == null || l.focus(), w(), f("createLink", n), p("https://"));
  }, L = (n) => {
    switch (n.cmd) {
      case "link":
        k();
        return;
      case "table":
        f("insertHTML", V);
        return;
      default:
        f(n.cmd, n.arg);
    }
  }, O = "flex shrink-0 items-center justify-center h-7 w-7 rounded-[7px] border-0 bg-transparent text-text-secondary cursor-pointer hover:bg-surface-base hover:text-primary hover:shadow-xs";
  return /* @__PURE__ */ s.jsxs("div", { className: "rounded-[14px] border border-default bg-surface-base overflow-hidden shadow-xs", children: [
    !a && /* @__PURE__ */ s.jsx("div", { className: "flex items-center gap-0.5 px-2 py-1.5 border-b border-subtle bg-neutral-subtle overflow-x-auto custom-scrollbar", children: G.map((n) => {
      const l = /* @__PURE__ */ s.jsx(
        "button",
        {
          type: "button",
          title: n.title,
          onMouseDown: (c) => {
            c.preventDefault(), L(n);
          },
          className: `${O} ${n.gap ? "ml-1.5" : ""}`,
          children: /* @__PURE__ */ s.jsx("i", { className: `fa-${n.regular ? "regular" : "solid"} ${n.icon} text-[12px]` })
        },
        n.cmd + n.icon
      );
      return n.cmd !== "link" ? l : /* @__PURE__ */ s.jsxs(R, { modal: !0, open: S, onOpenChange: g, children: [
        /* @__PURE__ */ s.jsx(v, { asChild: !0, children: l }),
        /* @__PURE__ */ s.jsx(N, { container: H(i.current), children: /* @__PURE__ */ s.jsxs(
          C,
          {
            sideOffset: 6,
            align: "start",
            className: "z-popover w-[290px] rounded-[13px] border border-default bg-surface-elevated p-3 shadow-float animate-fade-in-fast",
            children: [
              /* @__PURE__ */ s.jsx("div", { className: "text-[10px] font-bold uppercase tracking-[.08em] text-text-tertiary mb-2", children: "Bağlantı adresi" }),
              /* @__PURE__ */ s.jsxs("div", { className: "flex gap-2", children: [
                /* @__PURE__ */ s.jsx(
                  "input",
                  {
                    autoFocus: !0,
                    type: "url",
                    value: b,
                    onChange: (c) => p(c.target.value),
                    onKeyDown: (c) => {
                      c.key === "Enter" && x();
                    },
                    className: "flex-1 min-w-0 h-[34px] px-3 rounded-[9px] border border-default bg-neutral-subtle text-text-primary text-[12.5px] focus:border-focus focus:bg-surface-base focus:shadow-focus focus:outline-none"
                  }
                ),
                /* @__PURE__ */ s.jsx(
                  "button",
                  {
                    type: "button",
                    onClick: x,
                    className: "h-[34px] px-3.5 rounded-[9px] bg-primary text-white text-[12px] font-bold cursor-pointer hover:bg-primary-hover",
                    children: "Ekle"
                  }
                )
              ] })
            ]
          }
        ) })
      ] }, "link");
    }) }),
    /* @__PURE__ */ s.jsx(
      "div",
      {
        ref: i,
        contentEditable: !a,
        suppressContentEditableWarning: !0,
        role: "textbox",
        "aria-multiline": "true",
        "aria-readonly": a || void 0,
        "aria-label": o,
        "data-ph": a ? "Açıklama eklenmemiş." : r ?? "Bu görevin detayları nelerdir?",
        onInput: (n) => t == null ? void 0 : t(n.currentTarget.innerHTML),
        className: "apya-rte-surface min-h-[150px] p-4 text-[13.5px] leading-[1.7] text-text-primary bg-surface-base focus:outline-none",
        dangerouslySetInnerHTML: { __html: A.current }
      }
    )
  ] });
}
export {
  h as P,
  nt as R,
  d as S,
  tt as a,
  I as b,
  H as c,
  rt as d,
  q as e,
  J as f,
  Q as g,
  Z as i,
  X as p,
  M as s,
  et as t
};
