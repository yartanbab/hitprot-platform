import { j as e, r as u, b as X } from "./react-vendor-D7YDiBbi.js";
import { t as P, m as Z } from "./index-DgpuJ91w.js";
import { u as ee, B as T, c as Q, S as B, M as te, I as U, a as D, T as ne } from "./Dialog-BHF0cPzq.js";
import { a as re } from "./QueryProvider-D2Hvqdr9.js";
import { u as Y, r as se, T as ae } from "./registerServiceWorker-pidX-tlY.js";
import { C as ie } from "./Combobox-BsuZ2Fmj.js";
import { u as G, b as oe } from "./query-vendor-Db2mwxYI.js";
import { a as F, r as le } from "./httpClient-BNoyY5yK.js";
import { i as ce, s as W } from "./permanentRejection-SvaBclz0.js";
const ue = {
  light: { key: "Theme:Light", fallback: "Açık tema (Sıradaki: Koyu)" },
  dark: { key: "Theme:Dark", fallback: "Koyu tema (Sıradaki: Sistem)" },
  system: { key: "Theme:System", fallback: "Sistem teması (Sıradaki: Açık)" }
};
function de({ className: t = "" }) {
  const { preference: n, toggle: s } = ee(), r = ue[n], i = r ? P(r.key, r.fallback) : P("Theme:Toggle", "Tema değiştir");
  return /* @__PURE__ */ e.jsxs(
    "button",
    {
      type: "button",
      onClick: s,
      "aria-label": i,
      title: i,
      className: [
        "inline-flex items-center justify-center",
        "h-10 w-10 rounded-md",
        "bg-surface-raised text-text-secondary",
        "border border-default",
        "hover:bg-surface-elevated hover:text-text-primary",
        "focus-visible:outline-none focus-visible:shadow-focus",
        "transition-colors duration-fast ease-standard",
        t
      ].join(" "),
      children: [
        n === "light" && /* @__PURE__ */ e.jsx(me, {}),
        n === "dark" && /* @__PURE__ */ e.jsx(fe, {}),
        n === "system" && /* @__PURE__ */ e.jsx(xe, {})
      ]
    }
  );
}
function me() {
  return /* @__PURE__ */ e.jsxs(
    "svg",
    {
      xmlns: "http://www.w3.org/2000/svg",
      width: "20",
      height: "20",
      viewBox: "0 0 24 24",
      fill: "none",
      stroke: "currentColor",
      strokeWidth: "1.75",
      strokeLinecap: "round",
      strokeLinejoin: "round",
      "aria-hidden": "true",
      children: [
        /* @__PURE__ */ e.jsx("circle", { cx: "12", cy: "12", r: "4" }),
        /* @__PURE__ */ e.jsx("path", { d: "M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41M2 12h2M20 12h2M4.93 19.07l1.41-1.41M17.66 6.34l1.41-1.41" })
      ]
    }
  );
}
function fe() {
  return /* @__PURE__ */ e.jsx(
    "svg",
    {
      xmlns: "http://www.w3.org/2000/svg",
      width: "20",
      height: "20",
      viewBox: "0 0 24 24",
      fill: "none",
      stroke: "currentColor",
      strokeWidth: "1.75",
      strokeLinecap: "round",
      strokeLinejoin: "round",
      "aria-hidden": "true",
      children: /* @__PURE__ */ e.jsx("path", { d: "M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z" })
    }
  );
}
function xe() {
  return /* @__PURE__ */ e.jsxs(
    "svg",
    {
      xmlns: "http://www.w3.org/2000/svg",
      width: "20",
      height: "20",
      viewBox: "0 0 24 24",
      fill: "none",
      stroke: "currentColor",
      strokeWidth: "1.75",
      strokeLinecap: "round",
      strokeLinejoin: "round",
      "aria-hidden": "true",
      children: [
        /* @__PURE__ */ e.jsx("rect", { x: "2", y: "3", width: "20", height: "14", rx: "2", ry: "2" }),
        /* @__PURE__ */ e.jsx("path", { d: "M8 21h8M12 17v4" })
      ]
    }
  );
}
function he({ onFile: t }) {
  const n = u.useRef(null), [s, r] = X.useState(!1), i = Y(), l = u.useCallback(() => {
    var a;
    return (a = n.current) == null ? void 0 : a.click();
  }, []), c = u.useCallback((a) => {
    if (a) {
      if (!a.type.startsWith("image/")) {
        i.error("Resim dosyası gerekli", {
          description: "Lütfen JPG/PNG/HEIC fatura görseli seç."
        });
        return;
      }
      if (a.size > 10 * 1024 * 1024) {
        i.error("Dosya çok büyük", {
          description: "En fazla 10 MB. Lütfen daha düşük çözünürlükte çek."
        });
        return;
      }
      t(a);
    }
  }, [t, i]);
  return /* @__PURE__ */ e.jsxs(
    "div",
    {
      role: "button",
      tabIndex: 0,
      "aria-label": "Faturayı çek — kamerayı aç ya da görüntü sürükle",
      onClick: l,
      onKeyDown: (a) => {
        (a.key === "Enter" || a.key === " ") && (a.preventDefault(), l());
      },
      onDragOver: (a) => {
        a.preventDefault(), r(!0);
      },
      onDragLeave: () => r(!1),
      onDrop: (a) => {
        var x;
        a.preventDefault(), r(!1), c((x = a.dataTransfer.files) == null ? void 0 : x[0]);
      },
      className: Q(
        "flex flex-col items-center justify-center gap-4",
        "border-2 border-dashed rounded-xl p-8",
        "min-h-[60vh] mobile:min-h-[50vh]",
        "cursor-pointer select-none",
        "transition-colors duration-fast",
        "focus-visible:outline-none focus-visible:shadow-focus",
        s ? "border-brand-500 bg-brand-50" : "border-default bg-surface-raised hover:border-strong"
      ),
      children: [
        /* @__PURE__ */ e.jsx(pe, {}),
        /* @__PURE__ */ e.jsxs("div", { className: "text-center max-w-xs pointer-events-none", children: [
          /* @__PURE__ */ e.jsx("p", { className: "text-base font-semibold text-text-primary", children: "Faturayı çek" }),
          /* @__PURE__ */ e.jsx("p", { className: "text-sm text-text-secondary mt-1", children: "Mobilde direkt kamera açılır. Masaüstünde dosya sürükle ya da tıkla. Fotoğraf formun üstünde görünür; tutarı, tarihi ve tedarikçiyi ona bakarak girersin." })
        ] }),
        /* @__PURE__ */ e.jsx(
          T,
          {
            size: "lg",
            variant: "primary",
            onClick: (a) => {
              a.stopPropagation(), l();
            },
            className: "min-w-[220px]",
            children: "Kamerayı Aç"
          }
        ),
        /* @__PURE__ */ e.jsx(
          "input",
          {
            ref: n,
            type: "file",
            accept: "image/*",
            capture: "environment",
            className: "sr-only",
            onChange: (a) => {
              var x;
              return c((x = a.target.files) == null ? void 0 : x[0]);
            }
          }
        )
      ]
    }
  );
}
function pe() {
  return /* @__PURE__ */ e.jsxs(
    "svg",
    {
      width: "56",
      height: "56",
      viewBox: "0 0 24 24",
      fill: "none",
      stroke: "currentColor",
      strokeWidth: "1.5",
      strokeLinecap: "round",
      strokeLinejoin: "round",
      className: "text-text-tertiary",
      "aria-hidden": "true",
      children: [
        /* @__PURE__ */ e.jsx("path", { d: "M14.5 4h-5L7 7H4a2 2 0 0 0-2 2v9a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V9a2 2 0 0 0-2-2h-3l-2.5-3z" }),
        /* @__PURE__ */ e.jsx("circle", { cx: "12", cy: "13", r: "4" })
      ]
    }
  );
}
const ge = [
  { value: "0", label: "Genel / Diğer" },
  { value: "1", label: "Ofis / Kira" },
  { value: "2", label: "Seyahat / Ulaşım" },
  { value: "3", label: "Personel / Maaş" },
  { value: "4", label: "Malzeme / Sarf" },
  { value: "5", label: "Hizmet / Danışmanlık" },
  { value: "6", label: "Vergi / Harç" }
], be = ["TRY", "USD", "EUR"], K = {
  attach: "Fotoğraf kayda fiş olarak eklenir; Belgeler'de de görünür.",
  offline: "Bağlantı yokken fotoğraf kayda eklenmez. Gider gönderildikten sonra fişi gider düzenleme penceresinden ekleyebilirsin.",
  none: "Fotoğraf yalnız bu ekranda görünür, kayda eklenmez."
}, _ = [
  "block w-full min-h-[44px] rounded-md border border-default bg-surface-base text-text-primary",
  "px-3 py-2 text-sm",
  "focus-visible:outline-none focus-visible:shadow-focus focus-visible:border-focus"
].join(" ");
function ye({
  open: t,
  onOpenChange: n,
  previewUrl: s,
  onSubmit: r,
  isSubmitting: i,
  context: l,
  lines: c,
  onProjectChange: a,
  isOffline: x,
  receiptMode: C = "none"
}) {
  var M;
  const [d, k] = u.useState($), [I, j] = u.useState(!1);
  u.useEffect(() => {
    k($());
  }, [s]);
  const b = (o) => (f) => k((N) => ({ ...N, [o]: f != null && f.target ? f.target.value : f })), S = !!(c != null && c.requiresBudgetLine), v = S && !d.budgetLineId, p = async (o) => {
    if (o.preventDefault(), i || v) return;
    const f = {
      ...d,
      amount: typeof d.amount == "number" ? d.amount : parseFloat(d.amount)
    };
    await r(f);
  };
  return /* @__PURE__ */ e.jsx(B, { open: t, onOpenChange: n, children: /* @__PURE__ */ e.jsx(B.Content, { title: "Masraf detayları", description: "Fişteki bilgileri girin ve gönderin", children: /* @__PURE__ */ e.jsxs("form", { onSubmit: p, className: "flex flex-col flex-1 min-h-0", children: [
    /* @__PURE__ */ e.jsx("header", { className: "px-4 pt-2 pb-3 border-b border-subtle flex items-center justify-between", children: /* @__PURE__ */ e.jsx("h2", { className: "text-lg font-semibold", children: "Masraf Detayları" }) }),
    /* @__PURE__ */ e.jsxs("div", { className: "flex-1 overflow-y-auto px-4 py-4 flex flex-col gap-4", children: [
      x && /* @__PURE__ */ e.jsxs("div", { className: "rounded-xl border border-warning bg-warning-subtle px-3 py-2 text-[12.5px] text-warning", children: [
        /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-wifi-slash mr-1.5" }),
        "Bağlantı yok — kayıt ",
        /* @__PURE__ */ e.jsx("strong", { children: "cihazda saklanır" }),
        ", bağlantı gelince gönderilir."
      ] }),
      s && /* @__PURE__ */ e.jsxs("figure", { className: "flex flex-col gap-1.5", children: [
        /* @__PURE__ */ e.jsx(
          "img",
          {
            src: s,
            alt: "Çekilen fiş fotoğrafı",
            className: "max-h-64 w-full rounded-md border border-subtle bg-surface-sunken object-contain"
          }
        ),
        /* @__PURE__ */ e.jsx("figcaption", { className: "text-xs text-text-tertiary", children: K[C] ?? K.none })
      ] }),
      /* @__PURE__ */ e.jsx(w, { label: "Proje", children: /* @__PURE__ */ e.jsxs(
        "select",
        {
          className: _,
          value: d.projectId || "",
          onChange: (o) => {
            b("projectId")(o), a == null || a(o.target.value);
          },
          children: [
            /* @__PURE__ */ e.jsx("option", { value: "", children: "— Projesiz —" }),
            ((l == null ? void 0 : l.projects) ?? []).map((o) => /* @__PURE__ */ e.jsx("option", { value: o.id, children: o.name }, o.id))
          ]
        }
      ) }),
      d.projectId && (((M = c == null ? void 0 : c.lines) == null ? void 0 : M.length) ?? 0) > 0 && /* @__PURE__ */ e.jsx(w, { label: "Bütçe kalemi", required: S, children: /* @__PURE__ */ e.jsxs(
        "select",
        {
          className: _,
          value: d.budgetLineId || "",
          onChange: b("budgetLineId"),
          children: [
            /* @__PURE__ */ e.jsx("option", { value: "", children: "— Kalem seçin —" }),
            c.lines.map((o) => /* @__PURE__ */ e.jsx("option", { value: o.id, children: o.label }, o.id))
          ]
        }
      ) }),
      /* @__PURE__ */ e.jsx(w, { label: "Tutar", required: !0, children: /* @__PURE__ */ e.jsx(
        te,
        {
          value: d.amount,
          onValueChange: (o) => k((f) => ({ ...f, amount: o ?? "" })),
          currency: d.currency,
          currencies: be,
          onCurrencyChange: (o) => k((f) => ({ ...f, currency: o })),
          size: "lg",
          required: !0,
          min: 0.01
        }
      ) }),
      /* @__PURE__ */ e.jsx(w, { label: "Tarih", required: !0, children: /* @__PURE__ */ e.jsx(
        U,
        {
          type: "date",
          required: !0,
          size: "lg",
          value: d.date,
          onChange: b("date")
        }
      ) }),
      /* @__PURE__ */ e.jsx(w, { label: "Tedarikçi", required: !0, children: /* @__PURE__ */ e.jsx(
        U,
        {
          type: "text",
          required: !0,
          size: "lg",
          value: d.vendor,
          onChange: b("vendor"),
          placeholder: "örn. Migros A.Ş."
        }
      ) }),
      /* @__PURE__ */ e.jsx(w, { label: "Kategori", children: /* @__PURE__ */ e.jsx(
        ie,
        {
          options: ge,
          value: d.category,
          onChange: (o) => k((f) => ({ ...f, category: o })),
          placeholder: "Kategori seç"
        }
      ) }),
      /* @__PURE__ */ e.jsx(
        "button",
        {
          type: "button",
          onClick: () => j((o) => !o),
          className: "self-start text-sm text-text-link hover:underline focus-visible:outline-none focus-visible:shadow-focus rounded-sm",
          children: I ? "Daha az alan" : "Daha fazla alan"
        }
      ),
      I && /* @__PURE__ */ e.jsx(e.Fragment, { children: /* @__PURE__ */ e.jsx(w, { label: "Not", children: /* @__PURE__ */ e.jsx(
        "textarea",
        {
          rows: 2,
          value: d.note,
          onChange: b("note"),
          className: Q(
            "block w-full rounded-md border border-default bg-surface-base text-text-primary",
            "px-3 py-2 text-sm resize-none",
            "focus-visible:outline-none focus-visible:shadow-focus focus-visible:border-focus",
            "placeholder:text-text-tertiary"
          )
        }
      ) }) })
    ] }),
    /* @__PURE__ */ e.jsxs("footer", { className: "px-4 py-3 border-t border-subtle bg-surface-sunken flex items-center justify-between gap-2", children: [
      /* @__PURE__ */ e.jsxs("span", { className: "text-sm text-text-tertiary", children: [
        "Toplam:",
        " ",
        /* @__PURE__ */ e.jsx("span", { className: "font-tabular font-semibold text-text-primary", children: typeof d.amount == "number" && d.amount > 0 ? D(d.amount, d.currency) : "—" })
      ] }),
      /* @__PURE__ */ e.jsxs("div", { className: "flex gap-2", children: [
        /* @__PURE__ */ e.jsx(B.Close, { asChild: !0, children: /* @__PURE__ */ e.jsx(T, { type: "button", variant: "ghost", size: "md", children: "İptal" }) }),
        /* @__PURE__ */ e.jsx(
          T,
          {
            type: "submit",
            variant: "primary",
            size: "md",
            isLoading: i,
            loadingText: "Gönderiliyor...",
            children: "Gönder"
          }
        )
      ] })
    ] })
  ] }) }) });
}
function w({ label: t, required: n, children: s }) {
  return /* @__PURE__ */ e.jsxs("label", { className: "flex flex-col gap-1.5", children: [
    /* @__PURE__ */ e.jsxs("span", { className: "text-sm font-medium text-text-secondary", children: [
      t,
      n && /* @__PURE__ */ e.jsx("span", { className: "text-text-negative ml-0.5", children: "*" })
    ] }),
    s
  ] });
}
function $() {
  return {
    amount: "",
    currency: "TRY",
    date: (/* @__PURE__ */ new Date()).toISOString().slice(0, 10),
    vendor: "",
    category: "",
    note: ""
  };
}
function ke({ result: t, onAddAnother: n, onClose: s }) {
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col items-center justify-center gap-4 py-12 px-6 text-center", children: [
    /* @__PURE__ */ e.jsx(je, {}),
    /* @__PURE__ */ e.jsxs("div", { children: [
      /* @__PURE__ */ e.jsx("h2", { className: "text-xl font-semibold text-text-primary", children: "Masraf gönderildi" }),
      /* @__PURE__ */ e.jsxs("p", { className: "text-sm text-text-secondary mt-1", children: [
        (t == null ? void 0 : t.amount) && D(t.amount, t.currency || "TRY"),
        (t == null ? void 0 : t.vendor) && ` · ${t.vendor}`
      ] }),
      /* @__PURE__ */ e.jsx("p", { className: "text-xs text-text-tertiary mt-1", children: "Onaya gitti. Bildirim ile durumu takip edebilirsin." })
    ] }),
    /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-2 w-full max-w-xs", children: [
      /* @__PURE__ */ e.jsx(T, { variant: "primary", size: "lg", onClick: n, children: "Bir tane daha çek" }),
      /* @__PURE__ */ e.jsx(T, { variant: "ghost", size: "md", onClick: s, children: "Bitir" })
    ] })
  ] });
}
const je = () => /* @__PURE__ */ e.jsxs(
  "svg",
  {
    width: "64",
    height: "64",
    viewBox: "0 0 24 24",
    fill: "none",
    stroke: "currentColor",
    strokeWidth: "1.5",
    strokeLinecap: "round",
    strokeLinejoin: "round",
    className: "text-positive-500",
    "aria-hidden": "true",
    children: [
      /* @__PURE__ */ e.jsx("circle", { cx: "12", cy: "12", r: "10" }),
      /* @__PURE__ */ e.jsx("path", { d: "m9 12 2 2 4-4" })
    ]
  }
);
async function ve() {
  const t = await F.get("/api/app/project?MaxResultCount=200&Sorting=name");
  return {
    projects: ((t == null ? void 0 : t.items) ?? []).map((n) => ({ id: n.id, name: n.name, currency: n.currency }))
  };
}
async function we(t) {
  if (!t)
    return { lines: [], requiresBudgetLine: !1 };
  const n = await F.get(`/api/app/project-budget/record-form-lookup/${t}`);
  return {
    lines: ((n == null ? void 0 : n.lines) ?? []).map((s) => ({
      id: s.id,
      label: s.code ? `${s.code} · ${s.name}` : s.name,
      remaining: s.remainingAmount
    })),
    requiresBudgetLine: !!(n != null && n.requiresBudgetLine)
  };
}
function Ce(t) {
  const n = Number.parseInt(t, 10);
  return Number.isInteger(n) && n >= 0 ? n : 0;
}
function H(t) {
  return F.post("/api/app/expense", {
    title: t.title || t.vendor,
    amount: t.amount,
    currency: t.currency || "TRY",
    expenseDate: t.date,
    category: Ce(t.category),
    /* Form kasa sormaz (2026-12-12); yalnız eski çevrimdışı kuyruktaki kayıtta dolu gelebilir.
       Boş değer "" değil null gider — "" Guid?'e bağlanamaz. */
    cashAccountId: t.cashAccountId || null,
    projectId: t.projectId || null,
    budgetLineId: t.budgetLineId || null,
    description: t.description || t.note || null
  });
}
const Se = { "image/jpeg": ".jpg", "image/png": ".png", "image/gif": ".gif" };
function Ee(t, n) {
  const s = (t == null ? void 0 : t.name) ?? "", r = s.lastIndexOf("."), i = r > 0 ? s.slice(r).toLowerCase() : Se[t == null ? void 0 : t.type] ?? ".jpg";
  return ["Fiş", (n == null ? void 0 : n.title) || (n == null ? void 0 : n.vendor), n == null ? void 0 : n.date].map((c) => String(c ?? "").replace(/[\\/:*?"<>|]+/g, " ").replace(/\s+/g, " ").trim()).filter(Boolean).join(" - ").slice(0, 120) + i;
}
async function Ne(t, n, s) {
  var a, x;
  const r = new FormData();
  r.append("expenseId", t), r.append("file", n, Ee(n, s));
  const i = {}, l = le();
  l && (i.RequestVerificationToken = l);
  const c = await fetch("/Expenses/Capture?handler=AttachReceipt", {
    method: "POST",
    credentials: "include",
    headers: i,
    body: r
  });
  if (!c.ok) {
    let C = null;
    try {
      C = ((x = (a = await c.json()) == null ? void 0 : a.error) == null ? void 0 : x.message) ?? null;
    } catch {
    }
    throw new Error(C || `Fiş eklenemedi (${c.status}).`);
  }
}
const Le = "apya.expenseQueue.v1", Te = "apya.expenseQueue.rejected.v1", J = () => W(Le), O = () => W(Te);
function E(t = J()) {
  try {
    const n = window.localStorage.getItem(t), s = n ? JSON.parse(n) : [];
    return Array.isArray(s) ? s : [];
  } catch {
    return [];
  }
}
function R(t, n = J()) {
  try {
    return window.localStorage.setItem(n, JSON.stringify(t)), !0;
  } catch {
    return !1;
  }
}
function Ie() {
  return "q_" + Date.now().toString(36) + "_" + Math.random().toString(36).slice(2, 10);
}
const g = {
  /** Kuyruktaki kayıtlar (en eski önce). */
  list: E,
  count() {
    return E().length;
  },
  /**
   * Kuyruğa ekler. Depoya yazılamadıysa false döner — çağıran kullanıcıya
   * "kaydedemedik" demeli, "kaydedildi" DEMEMELİ.
   */
  enqueue(t) {
    const n = E();
    return n.push({ clientId: Ie(), queuedAt: (/* @__PURE__ */ new Date()).toISOString(), payload: t }), R(n);
  },
  remove(t) {
    R(E().filter((n) => n.clientId !== t));
  },
  /** Sunucunun kalıcı olarak reddettiği (4xx) kayıtlar — silinmez, ayrı tutulur. */
  rejected() {
    return E(O());
  },
  clear() {
    R([]);
  }
};
let q = !1;
async function Me(t) {
  if (q)
    return { sent: 0, failed: 0, remaining: g.count() };
  q = !0;
  let n = 0, s = 0, r = 0;
  try {
    for (const i of g.list())
      try {
        await t(i.payload), g.remove(i.clientId), n++;
      } catch (l) {
        if (ce(l)) {
          R(E(O()).concat({ ...i, rejectedAt: (/* @__PURE__ */ new Date()).toISOString(), error: (l == null ? void 0 : l.message) ?? null }), O()), g.remove(i.clientId), r++;
          continue;
        }
        s++;
        break;
      }
  } finally {
    q = !1;
  }
  return { sent: n, failed: s, rejected: r, remaining: g.count() };
}
function Re() {
  return G({
    queryKey: ["expense-capture", "context"],
    queryFn: ve,
    staleTime: 5 * 60 * 1e3
  });
}
function Ae(t) {
  return G({
    queryKey: ["expense-capture", "lines", t],
    queryFn: () => we(t),
    enabled: !!t,
    staleTime: 60 * 1e3
  });
}
function Be() {
  const [t, n] = u.useState(() => typeof navigator > "u" ? !0 : navigator.onLine !== !1), [s, r] = u.useState(() => g.count()), i = u.useCallback(() => r(g.count()), []);
  return u.useEffect(() => {
    const l = () => n(!0), c = () => n(!1);
    return window.addEventListener("online", l), window.addEventListener("offline", c), () => {
      window.removeEventListener("online", l), window.removeEventListener("offline", c);
    };
  }, []), { isOnline: t, queued: s, refreshQueued: i };
}
function qe() {
  return oe({
    retry: !1,
    /* Finansal işlem — duplicate önlenir */
    mutationFn: async ({ payload: t, photo: n = null }) => {
      if (typeof navigator > "u" || navigator.onLine !== !1) {
        const r = await H(t);
        if (!n || !(r != null && r.id))
          return { queued: !1, result: r, receiptAttached: !1, receiptError: null };
        try {
          return await Ne(r.id, n, t), { queued: !1, result: r, receiptAttached: !0, receiptError: null };
        } catch (i) {
          return { queued: !1, result: r, receiptAttached: !1, receiptError: (i == null ? void 0 : i.message) ?? "Fiş eklenemedi." };
        }
      }
      if (!g.enqueue(t))
        throw new Error("Cihazda yer kalmadı, kayıt saklanamadı. Bağlantı gelince tekrar deneyin.");
      return { queued: !0, result: null };
    }
  });
}
function ze(t) {
  return u.useCallback(async () => {
    if (g.count() === 0)
      return null;
    const n = await Me(H);
    return t == null || t(n), n;
  }, [t]);
}
const y = { CAPTURE: "capture", FORM: "form", SUCCESS: "success" }, Oe = 1500;
function De({ canAttachReceipt: t = !1 }) {
  const [n, s] = u.useState(y.CAPTURE), [r, i] = u.useState(null), [l, c] = u.useState(null), [a, x] = u.useState(null), [C, d] = u.useState(null), k = Re(), I = Ae(C), { isOnline: j, queued: b, refreshQueued: S } = Be(), v = qe(), p = Y(), M = u.useCallback((m) => {
    r && URL.revokeObjectURL(r), i(URL.createObjectURL(m)), c(m), s(y.FORM);
  }, [r]), o = u.useCallback(() => {
    r && URL.revokeObjectURL(r), i(null), c(null), x(null), v.reset(), s(y.CAPTURE);
  }, [r, v]), f = u.useCallback(async (m) => {
    try {
      const h = await v.mutateAsync({ payload: m, photo: t ? l : null });
      x(h.result), s(y.SUCCESS), S();
      const L = `${D(m.amount, m.currency)} — ${m.vendor || "Kayıt"}`;
      h.queued ? p.warning("Kuyruğa alındı", {
        description: "Bağlantı yok — bağlantı gelince otomatik gönderilecek."
      }) : h.receiptError ? p.warning("Masraf kaydedildi, fiş eklenemedi", {
        description: `${h.receiptError} Fişi gider düzenleme penceresinden ekleyebilirsin.`
      }) : p.success("Masraf kaydedildi", {
        description: h.receiptAttached ? `${L} · fiş eklendi` : L
      }), setTimeout(() => {
        o();
      }, Oe);
    } catch (h) {
      const L = ((h == null ? void 0 : h.validationErrors) ?? []).map((A) => A == null ? void 0 : A.message).filter(Boolean);
      p.error("Kayıt başarısız", {
        description: L.length ? L.join(" · ") : (h == null ? void 0 : h.message) ?? "Tekrar deneyebilirsin."
      });
    }
  }, [v, p, o, S, t, l]), N = ze((m) => {
    S(), m.sent > 0 ? p.success(`${m.sent} kayıt gönderildi`, {
      description: m.remaining > 0 ? `${m.remaining} kayıt hâlâ kuyrukta.` : "Kuyruk boşaldı."
    }) : m.failed > 0 && p.error("Kuyruk gönderilemedi", {
      description: `${m.remaining} kayıt cihazda bekliyor.`
    });
  });
  u.useEffect(() => {
    j && N();
  }, [j, N]);
  const V = u.useCallback(() => {
    r && URL.revokeObjectURL(r), window.location.href = "/Dashboard";
  }, [r]);
  return /* @__PURE__ */ e.jsxs("div", { className: "min-h-screen bg-surface-base text-text-primary", children: [
    /* @__PURE__ */ e.jsxs("header", { className: "sticky top-0 z-sticky bg-surface-raised/95 backdrop-blur-sm border-b border-default px-4 py-3 flex items-center justify-between", children: [
      /* @__PURE__ */ e.jsx("h1", { className: "text-base font-semibold", children: "Masraf Yakala" }),
      /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2", children: [
        !j && /* @__PURE__ */ e.jsxs("span", { className: "inline-flex items-center gap-1 rounded-full bg-warning-subtle px-2.5 py-1 text-[11.5px] font-semibold text-warning", children: [
          /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-wifi-slash" }),
          "Çevrimdışı"
        ] }),
        b > 0 && /* @__PURE__ */ e.jsxs(
          "button",
          {
            type: "button",
            onClick: N,
            className: "inline-flex min-h-[44px] items-center gap-1 rounded-full bg-accent-subtle px-3 text-[11.5px] font-semibold text-accent",
            children: [
              /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-cloud-arrow-up" }),
              b,
              " bekliyor"
            ]
          }
        ),
        /* @__PURE__ */ e.jsx(de, {})
      ] })
    ] }),
    /* @__PURE__ */ e.jsxs("main", { className: "max-w-2xl mx-auto p-4", children: [
      n === y.CAPTURE && /* @__PURE__ */ e.jsx(he, { onFile: M }),
      n === y.SUCCESS && /* @__PURE__ */ e.jsx(
        ke,
        {
          result: a,
          onAddAnother: o,
          onClose: V
        }
      )
    ] }),
    /* @__PURE__ */ e.jsx(
      ye,
      {
        open: n === y.FORM,
        onOpenChange: (m) => {
          m || s(y.CAPTURE);
        },
        previewUrl: r,
        onSubmit: f,
        isSubmitting: v.isPending,
        context: k.data,
        lines: I.data,
        onProjectChange: d,
        isOffline: !j,
        receiptMode: t ? j ? "attach" : "offline" : "none"
      }
    )
  ] });
}
se();
const z = document.getElementById("apya-expense-capture-root");
if (z) {
  const t = z.dataset.canAttachDocuments === "true";
  Z(
    z,
    "expense-capture",
    /* @__PURE__ */ e.jsx(ne, { children: /* @__PURE__ */ e.jsx(re, { children: /* @__PURE__ */ e.jsx(ae, { children: /* @__PURE__ */ e.jsx(De, { canAttachReceipt: t }) }) }) })
  );
}
