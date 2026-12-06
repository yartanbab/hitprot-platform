import { j as e, r as p, b as Me } from "./react-vendor-D7YDiBbi.js";
import { t as xe, n as F, E as bs, e as ys, R as gs, m as Da, I as vs, a as js } from "./index-DgpuJ91w.js";
import { D as zt, g as Lt, d as Pt, B as re, I as We, M as Ns } from "./Dialog-BHF0cPzq.js";
import { a as ut } from "./QueryProvider-D2Hvqdr9.js";
import { u as H, a as ie, b as ae } from "./query-vendor-Db2mwxYI.js";
import { C as Sa } from "./Combobox-BsuZ2Fmj.js";
import { U as Kt, u as $a } from "./useDirtyGuard-CS9NJSLR.js";
import { i as et, a as tt, s as ge, p as bt, d as Pa, b as Ht, R as Ea, c as Re, e as ws, f as ks, g as Cs, P as Ts } from "./RichTextEditorV3-COPhqVyn.js";
import { r as Ds } from "./httpClient-BNoyY5yK.js";
import { S as Ce } from "./Skeleton-0zr_K-5W.js";
import { R as Ie, T as Fe, P as Ae, C as ze, A as Ss, a as Mt, D as $s, b as Ps, c as Es, d as Bs, e as Is } from "./ui-vendor-UYevF8mE.js";
import { d as Ba } from "./draggableActivation-Ybw9Upbh.js";
import { i as Fs } from "./dataChanged-CDwwWMH8.js";
function As({
  open: t,
  onRequestClose: s,
  fullscreen: a,
  title: r,
  header: o,
  footer: i,
  children: n
}) {
  return /* @__PURE__ */ e.jsx(
    zt,
    {
      open: t,
      onOpenChange: (l) => {
        l || s();
      },
      children: /* @__PURE__ */ e.jsx(
        Lt,
        {
          title: r,
          fullscreen: a,
          onInteractOutside: (l) => {
            l.preventDefault(), s();
          },
          onEscapeKeyDown: (l) => {
            l.preventDefault(), s();
          },
          children: /* @__PURE__ */ e.jsxs("div", { className: "grid h-full min-h-0 grid-rows-[auto_1fr_auto]", children: [
            o,
            /* @__PURE__ */ e.jsx("div", { className: "min-h-0 overflow-y-auto overscroll-contain px-[var(--apya-space-5)] py-[var(--apya-space-4)]", children: n }),
            i
          ] })
        }
      )
    }
  );
}
function zs({ title: t, header: s, footer: a, children: r }) {
  return /* @__PURE__ */ e.jsx(
    "div",
    {
      className: "flex h-full min-h-[calc(100vh-120px)] flex-col rounded-xl border border-default bg-surface-elevated shadow-sm",
      "aria-label": t,
      children: /* @__PURE__ */ e.jsxs("div", { className: "grid h-full min-h-0 grid-rows-[auto_1fr_auto]", children: [
        s,
        /* @__PURE__ */ e.jsx("div", { className: "min-h-0 overflow-y-auto overscroll-contain px-[var(--apya-space-5)] py-[var(--apya-space-4)]", children: r }),
        a
      ] })
    }
  );
}
function Ls({ isPrivate: t }) {
  return t ? /* @__PURE__ */ e.jsxs(
    "span",
    {
      className: "inline-flex items-center gap-1.5 text-[13px] text-text-secondary",
      title: "Bu görev yalnızca yetkilendirilmiş kullanıcılar tarafından görüntülenebilir.",
      children: [
        /* @__PURE__ */ e.jsx("i", { className: "fa fa-lock text-text-tertiary", "aria-hidden": "true" }),
        "Sınırlı erişim"
      ]
    }
  ) : null;
}
const Et = {
  0: { text: "İptal", variant: "neutral" },
  1: { text: "Yapılacak", variant: "neutral" },
  2: { text: "Sürüyor", variant: "warning" },
  3: { text: "Testte", variant: "brand" },
  4: { text: "Tamamlandı", variant: "positive" }
}, Bt = {
  1: { text: "Düşük", variant: "positive" },
  2: { text: "Orta", variant: "neutral" },
  3: { text: "Yüksek", variant: "warning" },
  4: { text: "Kritik", variant: "negative" }
};
function Ks({
  task: t,
  canDelete: s,
  onClose: a,
  onDelete: r,
  onToggleFullscreen: o,
  fullscreen: i = !1
}) {
  const [n, l] = p.useState(!1), d = p.useRef(null);
  p.useEffect(() => {
    if (!n) return;
    const h = (j) => {
      d.current && !d.current.contains(j.target) && l(!1);
    }, m = (j) => {
      j.key === "Escape" && l(!1);
    };
    return document.addEventListener("mousedown", h), document.addEventListener("keydown", m), () => {
      document.removeEventListener("mousedown", h), document.removeEventListener("keydown", m);
    };
  }, [n]);
  const u = Et[t == null ? void 0 : t.status] ?? Et[1], b = Bt[t == null ? void 0 : t.priority] ?? Bt[2], f = () => {
    t != null && t.id && window.open(`/Tasks/Detail/${t.id}`, "_blank"), l(!1);
  }, x = () => {
    var m, j, y, N;
    const h = `${window.location.origin}/Tasks/Detail/${t.id}`;
    (m = navigator.clipboard) == null || m.writeText(h), (N = (y = (j = window == null ? void 0 : window.abp) == null ? void 0 : j.notify) == null ? void 0 : y.info) == null || N.call(y, "Bağlantı kopyalandı."), l(!1);
  };
  return /* @__PURE__ */ e.jsx("header", { className: "flex-none border-b border-subtle px-[var(--apya-space-5)] py-[var(--apya-space-4)]", children: /* @__PURE__ */ e.jsxs("div", { className: "flex items-start justify-between gap-[var(--apya-space-4)]", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "min-w-0", children: [
      /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2 text-[13px] text-text-tertiary", children: [
        /* @__PURE__ */ e.jsx("i", { className: "fa fa-list-check", "aria-hidden": "true" }),
        /* @__PURE__ */ e.jsx("span", { children: "Görev" })
      ] }),
      /* @__PURE__ */ e.jsx("h2", { className: "mt-1 truncate text-xl font-semibold text-text-primary", children: t == null ? void 0 : t.title }),
      /* @__PURE__ */ e.jsxs("div", { className: "mt-2 flex flex-wrap items-center gap-2", children: [
        /* @__PURE__ */ e.jsx(Pt, { variant: u.variant, children: u.text }),
        /* @__PURE__ */ e.jsx(Pt, { variant: b.variant, children: b.text }),
        /* @__PURE__ */ e.jsx(Ls, { isPrivate: t == null ? void 0 : t.isPrivate })
      ] })
    ] }),
    /* @__PURE__ */ e.jsxs("div", { className: "flex flex-none items-center gap-1", children: [
      /* @__PURE__ */ e.jsx(
        "button",
        {
          type: "button",
          "aria-label": i ? "Küçült" : "Tam ekrana büyüt",
          onClick: o,
          className: "mobile:hidden grid h-9 w-9 place-items-center rounded-[var(--apya-radius-md)] text-text-secondary hover:bg-surface-raised hover:text-text-primary focus-visible:outline-none focus-visible:shadow-focus",
          children: /* @__PURE__ */ e.jsx("i", { className: i ? "fa fa-compress" : "fa fa-expand", "aria-hidden": "true" })
        }
      ),
      /* @__PURE__ */ e.jsxs("div", { className: "relative", ref: d, children: [
        /* @__PURE__ */ e.jsx(
          "button",
          {
            type: "button",
            "aria-label": "Görev işlemleri",
            "aria-haspopup": "menu",
            "aria-expanded": n,
            onClick: () => l((h) => !h),
            className: "grid h-9 w-9 place-items-center rounded-[var(--apya-radius-md)] text-text-secondary hover:bg-surface-raised hover:text-text-primary focus-visible:outline-none focus-visible:shadow-focus",
            children: /* @__PURE__ */ e.jsx("i", { className: "fa fa-ellipsis", "aria-hidden": "true" })
          }
        ),
        n && /* @__PURE__ */ e.jsxs(
          "div",
          {
            role: "menu",
            className: "absolute right-0 z-popover mt-1 w-56 rounded-[var(--apya-radius-lg)] border border-default bg-surface-elevated py-1 shadow-xl",
            children: [
              /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  role: "menuitem",
                  onClick: f,
                  className: "flex w-full items-center gap-2 px-3 py-2 text-left text-sm text-text-primary hover:bg-surface-raised",
                  children: [
                    /* @__PURE__ */ e.jsx("i", { className: "fa fa-arrow-up-right-from-square w-4 text-text-tertiary", "aria-hidden": "true" }),
                    "Yeni sekmede aç"
                  ]
                }
              ),
              /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  role: "menuitem",
                  onClick: x,
                  className: "flex w-full items-center gap-2 px-3 py-2 text-left text-sm text-text-primary hover:bg-surface-raised",
                  children: [
                    /* @__PURE__ */ e.jsx("i", { className: "fa fa-link w-4 text-text-tertiary", "aria-hidden": "true" }),
                    "Bağlantıyı kopyala"
                  ]
                }
              ),
              /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  role: "menuitem",
                  disabled: !0,
                  title: "Yakında",
                  className: "flex w-full cursor-not-allowed items-center gap-2 px-3 py-2 text-left text-sm text-text-tertiary",
                  children: [
                    /* @__PURE__ */ e.jsx("i", { className: "fa fa-copy w-4", "aria-hidden": "true" }),
                    "Çoğalt",
                    /* @__PURE__ */ e.jsx("span", { className: "ml-auto text-[11px]", children: "Yakında" })
                  ]
                }
              ),
              s && /* @__PURE__ */ e.jsxs(e.Fragment, { children: [
                /* @__PURE__ */ e.jsx("div", { className: "my-1 h-px bg-border-subtle" }),
                /* @__PURE__ */ e.jsxs(
                  "button",
                  {
                    type: "button",
                    role: "menuitem",
                    onClick: () => {
                      l(!1), r();
                    },
                    className: "flex w-full items-center gap-2 px-3 py-2 text-left text-sm text-text-negative hover:bg-surface-raised",
                    children: [
                      /* @__PURE__ */ e.jsx("i", { className: "fa fa-trash w-4", "aria-hidden": "true" }),
                      "Sil"
                    ]
                  }
                )
              ] })
            ]
          }
        )
      ] }),
      /* @__PURE__ */ e.jsx(
        "button",
        {
          type: "button",
          "aria-label": "Kapat",
          onClick: a,
          className: "grid h-9 w-9 place-items-center rounded-[var(--apya-radius-md)] text-text-secondary hover:bg-surface-raised hover:text-text-primary focus-visible:outline-none focus-visible:shadow-focus",
          children: /* @__PURE__ */ e.jsx("i", { className: "fa fa-xmark", "aria-hidden": "true" })
        }
      )
    ] })
  ] }) });
}
const Ms = (t) => t ? new Intl.DateTimeFormat("tr-TR", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" }).format(new Date(t)) : null;
function Rs({ lastSavedAt: t, isDirty: s, isSaving: a, onCancel: r, onSave: o }) {
  const i = Ms(t);
  return /* @__PURE__ */ e.jsx("footer", { className: "flex-none border-t border-subtle px-[var(--apya-space-5)] py-[var(--apya-space-3)]", children: /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-[var(--apya-space-4)]", children: [
    /* @__PURE__ */ e.jsx("span", { className: "truncate text-[13px] text-text-tertiary", children: i ? `Son kayıt: ${i}` : " " }),
    /* @__PURE__ */ e.jsxs("div", { className: "flex flex-none items-center gap-2", children: [
      /* @__PURE__ */ e.jsx(re, { variant: "secondary", onClick: r, disabled: a, children: "Vazgeç" }),
      /* @__PURE__ */ e.jsx(
        re,
        {
          variant: "primary",
          onClick: () => o == null ? void 0 : o(),
          disabled: !s || !o,
          isLoading: a,
          loadingText: "Kaydediliyor…",
          children: "Kaydet"
        }
      )
    ] })
  ] }) });
}
const Wt = "block h-10 w-full rounded-md border border-default bg-surface-base px-3 text-sm text-text-primary focus-visible:outline-none focus-visible:shadow-focus focus-visible:border-focus", qs = "block w-full rounded-md border border-default bg-surface-base px-3 py-2 text-sm text-text-primary placeholder:text-text-tertiary focus-visible:outline-none focus-visible:shadow-focus focus-visible:border-focus";
function Ne({ label: t, htmlFor: s, error: a, children: r }) {
  return /* @__PURE__ */ e.jsxs("div", { children: [
    /* @__PURE__ */ e.jsx("label", { htmlFor: s, className: "mb-1 block text-[13px] font-medium text-text-secondary", children: t }),
    r,
    a && /* @__PURE__ */ e.jsx("p", { className: "mt-1 text-[13px] text-text-negative", children: a })
  ] });
}
function Gs({ value: t, onChange: s }) {
  const [a, r] = p.useState(""), o = () => {
    const i = a.trim();
    i && !t.includes(i) && s([...t, i]), r("");
  };
  return /* @__PURE__ */ e.jsxs("div", { children: [
    /* @__PURE__ */ e.jsx("div", { className: "mb-1.5 flex flex-wrap gap-1.5", children: t.map((i) => /* @__PURE__ */ e.jsxs(Pt, { variant: "neutral", children: [
      i,
      /* @__PURE__ */ e.jsx(
        "button",
        {
          type: "button",
          "aria-label": `${i} etiketini kaldır`,
          onClick: () => s(t.filter((n) => n !== i)),
          className: "ml-1",
          children: "×"
        }
      )
    ] }, i)) }),
    /* @__PURE__ */ e.jsx(
      We,
      {
        value: a,
        onChange: (i) => r(i.target.value),
        onKeyDown: (i) => {
          i.key === "Enter" || i.key === "," ? (i.preventDefault(), o()) : i.key === "Backspace" && !a && t.length && s(t.slice(0, -1));
        },
        onBlur: o,
        placeholder: "Etiket yazıp Enter'a basın"
      }
    )
  ] });
}
function Ys({
  values: t,
  errors: s,
  onFieldChange: a,
  assigneeOptions: r = [],
  isLoadingAssignees: o = !1
}) {
  return /* @__PURE__ */ e.jsxs("div", { className: "space-y-[var(--apya-space-4)]", children: [
    /* @__PURE__ */ e.jsx(Ne, { label: "Başlık", htmlFor: "task-title", error: s.title, children: /* @__PURE__ */ e.jsx(
      We,
      {
        id: "task-title",
        value: t.title,
        onChange: (i) => a("title", i.target.value),
        invalid: !!s.title
      }
    ) }),
    /* @__PURE__ */ e.jsxs("div", { className: "grid grid-cols-2 gap-[var(--apya-space-4)]", children: [
      /* @__PURE__ */ e.jsx(Ne, { label: "Durum", htmlFor: "task-status", children: /* @__PURE__ */ e.jsx(
        "select",
        {
          id: "task-status",
          value: t.status,
          onChange: (i) => a("status", Number(i.target.value)),
          className: Wt,
          children: Object.entries(Et).map(([i, n]) => /* @__PURE__ */ e.jsx("option", { value: i, children: n.text }, i))
        }
      ) }),
      /* @__PURE__ */ e.jsx(Ne, { label: "Öncelik", htmlFor: "task-priority", children: /* @__PURE__ */ e.jsx(
        "select",
        {
          id: "task-priority",
          value: t.priority,
          onChange: (i) => a("priority", Number(i.target.value)),
          className: Wt,
          children: Object.entries(Bt).map(([i, n]) => /* @__PURE__ */ e.jsx("option", { value: i, children: n.text }, i))
        }
      ) })
    ] }),
    /* @__PURE__ */ e.jsx(Ne, { label: "Atanan", htmlFor: "task-assignee", children: /* @__PURE__ */ e.jsx(
      Sa,
      {
        id: "task-assignee",
        options: r,
        value: t.assigneeId,
        onChange: (i) => a("assigneeId", i),
        placeholder: o ? "Yükleniyor…" : "Atanacak kişi seç",
        disabled: o
      }
    ) }),
    /* @__PURE__ */ e.jsxs("div", { className: "grid grid-cols-2 gap-[var(--apya-space-4)]", children: [
      /* @__PURE__ */ e.jsx(Ne, { label: "Başlangıç Tarihi", htmlFor: "task-start", error: s.startDate, children: /* @__PURE__ */ e.jsx(
        We,
        {
          id: "task-start",
          type: "date",
          value: t.startDate,
          onChange: (i) => a("startDate", i.target.value),
          invalid: !!s.startDate
        }
      ) }),
      /* @__PURE__ */ e.jsx(Ne, { label: "Son Tarih", htmlFor: "task-due", error: s.dueDate, children: /* @__PURE__ */ e.jsx(
        We,
        {
          id: "task-due",
          type: "date",
          value: t.dueDate,
          onChange: (i) => a("dueDate", i.target.value),
          invalid: !!s.dueDate
        }
      ) })
    ] }),
    /* @__PURE__ */ e.jsx(Ne, { label: "Etiketler", htmlFor: "task-tags-input", children: /* @__PURE__ */ e.jsx(Gs, { value: t.tagNames, onChange: (i) => a("tagNames", i) }) }),
    /* @__PURE__ */ e.jsx(Ne, { label: "Açıklama", htmlFor: "task-description", children: /* @__PURE__ */ e.jsx(
      "textarea",
      {
        id: "task-description",
        rows: 5,
        value: t.description,
        onChange: (i) => a("description", i.target.value),
        className: qs
      }
    ) })
  ] });
}
const Jt = (t) => t ? new Intl.DateTimeFormat("tr-TR", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" }).format(new Date(t)) : "—";
function Ve({ label: t, value: s }) {
  return /* @__PURE__ */ e.jsxs("div", { children: [
    /* @__PURE__ */ e.jsx("dt", { className: "text-[13px] text-text-tertiary", children: t }),
    /* @__PURE__ */ e.jsx("dd", { className: "mt-0.5 text-text-primary", children: s ?? "—" })
  ] });
}
function _s({ task: t, creatorName: s, lastModifierName: a }) {
  return /* @__PURE__ */ e.jsxs("aside", { className: "space-y-[var(--apya-space-4)] rounded-[var(--apya-radius-lg)] border border-subtle bg-surface-sunken p-[var(--apya-space-4)]", children: [
    /* @__PURE__ */ e.jsx("h3", { className: "text-[13px] font-semibold text-text-secondary", children: "Detaylar" }),
    /* @__PURE__ */ e.jsxs("dl", { className: "space-y-3 text-sm", children: [
      /* @__PURE__ */ e.jsx(Ve, { label: "Oluşturan", value: s }),
      /* @__PURE__ */ e.jsx(Ve, { label: "Oluşturulma zamanı", value: Jt(t.creationTime) }),
      /* @__PURE__ */ e.jsx(Ve, { label: "Güncelleyen", value: a }),
      /* @__PURE__ */ e.jsx(Ve, { label: "Son güncelleme zamanı", value: Jt(t.lastModificationTime) }),
      /* @__PURE__ */ e.jsx(Ve, { label: "Proje", value: t.projectName })
    ] })
  ] });
}
const Us = "group relative flex shrink-0 items-center gap-2 whitespace-nowrap border-b-2 border-transparent px-3 py-2.5 text-sm font-medium text-text-secondary hover:text-text-primary focus-visible:outline-none focus-visible:shadow-focus", Vs = "border-brand-500 text-text-primary";
function Os({ tabs: t, activeCode: s, onSelect: a, onOpenPicker: r, pickerOpen: o }) {
  const i = p.useRef(/* @__PURE__ */ new Map()), n = (d) => {
    var u;
    a(d.code), (u = i.current.get(d.code)) == null || u.focus();
  }, l = (d, u) => {
    d.key === "ArrowRight" ? (d.preventDefault(), n(t[(u + 1) % t.length])) : d.key === "ArrowLeft" ? (d.preventDefault(), n(t[(u - 1 + t.length) % t.length])) : d.key === "Home" ? (d.preventDefault(), n(t[0])) : d.key === "End" && (d.preventDefault(), n(t[t.length - 1]));
  };
  return /* @__PURE__ */ e.jsxs("div", { className: "flex items-center border-b border-subtle", children: [
    /* @__PURE__ */ e.jsx("div", { role: "tablist", "aria-label": "Görev özellikleri", className: "flex min-w-0 flex-1 overflow-x-auto", children: t.map((d, u) => {
      const b = d.code === s;
      return /* @__PURE__ */ e.jsxs(
        "button",
        {
          ref: (f) => {
            f ? i.current.set(d.code, f) : i.current.delete(d.code);
          },
          type: "button",
          role: "tab",
          id: `task-tab-${d.code}`,
          "aria-selected": b,
          "aria-controls": "task-feature-tabpanel",
          tabIndex: b ? 0 : -1,
          onClick: () => a(d.code),
          onKeyDown: (f) => l(f, u),
          className: `${Us} ${b ? Vs : ""}`,
          children: [
            /* @__PURE__ */ e.jsx("i", { className: `fa ${d.icon}`, "aria-hidden": "true" }),
            d.title
          ]
        },
        d.code
      );
    }) }),
    /* @__PURE__ */ e.jsx(
      "button",
      {
        type: "button",
        "aria-label": "Özellik ekle",
        "aria-haspopup": "dialog",
        "aria-expanded": o,
        onClick: r,
        className: "mx-1 grid h-8 w-8 flex-none place-items-center rounded-[var(--apya-radius-md)] text-text-secondary hover:bg-surface-raised hover:text-text-primary focus-visible:outline-none focus-visible:shadow-focus",
        children: /* @__PURE__ */ e.jsx("i", { className: "fa fa-plus", "aria-hidden": "true" })
      }
    )
  ] });
}
const Qs = {
  gorev: "Görev",
  iletisim: "İletişim",
  gecmis: "Geçmiş",
  finans: "Finans",
  ileri: "İleri Özellikler"
};
function Hs({ entries: t, onAdd: s, onRemove: a, busyCode: r }) {
  const [o, i] = p.useState(""), n = p.useMemo(() => {
    const l = o.trim().toLocaleLowerCase("tr-TR"), d = l ? t.filter((b) => b.title.toLocaleLowerCase("tr-TR").includes(l)) : t, u = /* @__PURE__ */ new Map();
    return d.forEach((b) => {
      const f = u.get(b.category) ?? [];
      f.push(b), u.set(b.category, f);
    }), u;
  }, [t, o]);
  return /* @__PURE__ */ e.jsxs(
    "div",
    {
      role: "dialog",
      "aria-label": "Özellik ekle",
      className: "absolute right-0 top-full z-popover mt-1 w-72 rounded-[var(--apya-radius-lg)] border border-default bg-surface-elevated p-2 shadow-xl",
      children: [
        /* @__PURE__ */ e.jsx(
          We,
          {
            autoFocus: !0,
            value: o,
            onChange: (l) => i(l.target.value),
            placeholder: "Özellik ara…",
            "aria-label": "Özellik ara"
          }
        ),
        /* @__PURE__ */ e.jsxs("div", { className: "mt-2 max-h-80 overflow-y-auto", children: [
          n.size === 0 && /* @__PURE__ */ e.jsx("p", { className: "px-2 py-3 text-sm text-text-tertiary", children: "Sonuç bulunamadı." }),
          [...n.entries()].map(([l, d]) => /* @__PURE__ */ e.jsxs("div", { className: "mb-2", children: [
            /* @__PURE__ */ e.jsx("p", { className: "px-2 py-1 text-[11px] font-semibold uppercase text-text-tertiary", children: Qs[l] ?? l }),
            d.map((u) => /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2 rounded-md px-2 py-1.5 hover:bg-surface-raised", children: [
              /* @__PURE__ */ e.jsx("i", { className: `fa ${u.icon} w-4 text-text-tertiary`, "aria-hidden": "true" }),
              /* @__PURE__ */ e.jsx("span", { className: "flex-1 truncate text-sm text-text-primary", children: u.title }),
              !u.implemented && /* @__PURE__ */ e.jsx("span", { className: "text-[11px] text-text-tertiary", children: "Yakında" }),
              u.implemented && !u.isAssigned && /* @__PURE__ */ e.jsx(
                "button",
                {
                  type: "button",
                  disabled: r === u.code,
                  onClick: () => s(u.code),
                  className: "text-[13px] font-medium text-brand-700 hover:underline disabled:opacity-50",
                  children: "Ekle"
                }
              ),
              u.implemented && u.isAssigned && /* @__PURE__ */ e.jsx(
                "button",
                {
                  type: "button",
                  disabled: r === u.code,
                  onClick: () => a(u.code),
                  className: "text-[13px] font-medium text-text-negative hover:underline disabled:opacity-50",
                  children: "Kaldır"
                }
              )
            ] }, u.code))
          ] }, l))
        ] })
      ]
    }
  );
}
function Ws({ trail: t = [], current: s, onNavigate: a }) {
  return t.length === 0 ? null : /* @__PURE__ */ e.jsxs("nav", { "aria-label": "Görev gezinme yolu", className: "flex items-center gap-1.5 text-sm text-text-secondary", children: [
    t.map((r) => /* @__PURE__ */ e.jsxs(Me.Fragment, { children: [
      /* @__PURE__ */ e.jsx(
        "button",
        {
          type: "button",
          onClick: () => a == null ? void 0 : a(r.id),
          className: "hover:underline hover:text-text-primary",
          children: r.title
        }
      ),
      /* @__PURE__ */ e.jsx("span", { "aria-hidden": "true", children: "/" })
    ] }, r.id)),
    /* @__PURE__ */ e.jsx("span", { className: "font-medium text-text-primary", children: s.title })
  ] });
}
function Js(t) {
  var r, o, i;
  const s = (i = (o = (r = window == null ? void 0 : window.apya) == null ? void 0 : r.platform) == null ? void 0 : o.tasks) == null ? void 0 : i.task;
  if (!s) return Promise.reject(new Error("ABP görev servisi yüklenmedi."));
  const a = s.get(t);
  return Promise.resolve(a).catch((n) => {
    var d;
    const l = (d = a == null ? void 0 : a.jqXHR) == null ? void 0 : d.status;
    throw n && typeof n == "object" && n.status == null && l && (n.status = l), n;
  });
}
function Rt(t) {
  return H({
    queryKey: ["task-detail", t],
    queryFn: () => Js(t),
    enabled: !!t,
    /* Detay düzenlenebilir canlı kayıt: kanban, liste ve proje konsolu aynı
       görevi React Query dışından değiştiriyor. Her açılışta (modal yeni
       QueryClient kurar), göreve dönüşte ve sekme odağında yeniden çekilir;
       oturum önbelleğine yazılmaz. Gelen yeni değer useTaskForm'da kullanıcının
       dokunmadığı alanlara işlenir (rebase). */
    staleTime: 0,
    meta: { persist: !1 },
    /* retry:1 önceden ~1s backoff'la hata state'ini geciktiriyordu (izin/tenant
       hatalarında retry hiçbir şeyi düzeltmez, yalnız kullanıcıyı bekletir). */
    retry: !1
  });
}
function ne(t) {
  var s, a, r;
  return !!((r = (a = (s = window == null ? void 0 : window.abp) == null ? void 0 : s.auth) == null ? void 0 : a.isGranted) != null && r.call(a, t));
}
const Zs = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i, qt = "task";
function Ia() {
  if (typeof window > "u") return null;
  const t = new URLSearchParams(window.location.search).get(qt);
  return t && Zs.test(t) ? t : null;
}
function Gt() {
  if (typeof window > "u") return;
  const t = new URL(window.location.href);
  t.searchParams.delete(qt), window.history.replaceState(null, "", t.pathname + t.search + t.hash);
}
function Fa(t, s) {
  const a = p.useRef(s);
  a.current = s, p.useEffect(() => {
    if (!t || Ia() === t) return;
    const r = new URL(window.location.href);
    r.searchParams.set(qt, t), window.history.pushState({ apyaTask: t }, "", r.pathname + r.search + r.hash);
  }, [t]), p.useEffect(() => {
    const r = () => {
      var o;
      (o = a.current) == null || o.call(a);
    };
    return window.addEventListener("popstate", r), () => window.removeEventListener("popstate", r);
  }, []);
}
const Xs = {
  title: "",
  description: "",
  startDate: "",
  dueDate: "",
  status: 1,
  boardColumnId: null,
  priority: 2,
  assigneeId: null,
  tagNames: [],
  isPrivate: !1,
  projectId: null,
  estimatedHours: null,
  taskType: "",
  sprint: "",
  budgetLineId: null,
  plannedAmount: null
};
function Zt(t) {
  return t ? {
    title: t.title ?? "",
    description: t.description ?? "",
    startDate: t.startDate ? t.startDate.slice(0, 10) : "",
    dueDate: t.dueDate ? t.dueDate.slice(0, 10) : "",
    status: t.status ?? 1,
    /* Özel kanban kolonu bağı: Durum menüsünde özel kolon bir durum gibi seçilir. */
    boardColumnId: t.boardColumnId ?? null,
    priority: t.priority ?? 2,
    assigneeId: t.assigneeId ?? null,
    tagNames: (t.tags ?? []).map((s) => s.name),
    isPrivate: !!t.isPrivate,
    projectId: t.projectId ?? null,
    estimatedHours: t.estimatedHours ?? null,
    taskType: t.taskType ?? "",
    sprint: t.sprint ?? "",
    budgetLineId: t.budgetLineId ?? null,
    plannedAmount: t.plannedAmount ?? null
  } : Xs;
}
const Aa = (t, s) => JSON.stringify(t) === JSON.stringify(s);
function Xt(t, s, a) {
  const r = {};
  for (const o of Object.keys(a)) r[o] = Aa(t[o], s[o]) ? a[o] : t[o];
  return r;
}
function za(t) {
  const [s, a] = p.useState(t == null ? void 0 : t.id), r = p.useMemo(() => Zt(t), [t]), [o, i] = p.useState(r), [n, l] = p.useState(r), [d, u] = p.useState({});
  if ((t == null ? void 0 : t.id) !== s || r !== o && !Aa(r, o)) {
    const y = (t == null ? void 0 : t.id) !== void 0 && t.id === s;
    a(t == null ? void 0 : t.id), i(r), l(y ? Xt(n, o, r) : r), y || u({});
  }
  const b = p.useCallback((y, N) => {
    l((c) => ({ ...c, [y]: N })), u((c) => {
      if (!c[y] && !(y === "startDate" && c.dueDate)) return c;
      const g = { ...c };
      return delete g[y], y === "startDate" && delete g.dueDate, g;
    });
  }, []), f = p.useMemo(
    () => JSON.stringify(n) !== JSON.stringify(r),
    [n, r]
  ), x = p.useCallback(() => {
    const y = {};
    return n.title.trim() || (y.title = xe("Tasks:Detail:Validation:TitleRequired", "Başlık zorunlu.")), n.startDate || (y.startDate = xe("Tasks:Detail:Validation:StartDateRequired", "Başlangıç tarihi zorunlu.")), n.dueDate && n.startDate && n.dueDate < n.startDate && (y.dueDate = xe("Tasks:Detail:Validation:DueBeforeStart", "Son tarih başlangıç tarihinden önce olamaz.")), u(y), Object.keys(y).length === 0;
  }, [n]), h = p.useCallback(() => ({
    title: n.title.trim(),
    description: n.description || null,
    startDate: n.startDate,
    dueDate: n.dueDate || null,
    status: n.status,
    priority: n.priority,
    assigneeId: n.assigneeId,
    boardColumnId: n.boardColumnId ?? null,
    projectId: n.projectId ?? null,
    parentTaskId: (t == null ? void 0 : t.parentTaskId) ?? null,
    isPrivate: !!n.isPrivate,
    predecessorIds: (t == null ? void 0 : t.predecessorIds) ?? [],
    tagNames: n.tagNames,
    estimatedHours: n.estimatedHours,
    taskType: n.taskType || null,
    sprint: n.sprint || null,
    /* DTO'dan DÜŞÜRÜLEMEZ: UpdateAsync bu iki alanı koşulsuz uyguluyor
       (task.SetBudgetLink), dolayısıyla gönderilmediklerinde görevin bütçe
       bağı HER kayıtta sessizce siliniyordu. Eski Razor modali aynı tuzağa
       karşı "koru" bloğu yazmıştı (Tasks/EditModal.cshtml.cs); burada alanlar
       form state'inde taşındığı için koruma kendiliğinden oluşuyor. */
    budgetLineId: n.budgetLineId ?? null,
    plannedAmount: n.plannedAmount ?? null
  }), [n, t]), m = p.useCallback(() => {
    l(r), u({});
  }, [r]), j = p.useCallback((y, N) => {
    if (!N) return;
    const c = Zt(N);
    l((g) => Xt(g, y, c));
  }, []);
  return { values: n, setField: b, isDirty: f, errors: d, validate: x, toUpdateDto: h, reset: m, commitSaved: j };
}
function ea(t) {
  return [t.name, t.surname].filter(Boolean).join(" ") || t.userName;
}
function er() {
  var s, a, r;
  const t = (r = (a = (s = window == null ? void 0 : window.apya) == null ? void 0 : s.platform) == null ? void 0 : a.tasks) == null ? void 0 : r.task;
  return t ? Promise.resolve(t.getUsersLookup()) : Promise.reject(new Error("ABP görev servisi yüklenmedi."));
}
function La() {
  var o;
  const t = H({
    queryKey: ["task-detail", "users-lookup"],
    queryFn: er,
    staleTime: 3e5,
    retry: !1
  }), s = ((o = t.data) == null ? void 0 : o.items) ?? [], a = s.map((i) => ({ value: i.id, label: ea(i) })), r = new Map(s.map((i) => [i.id, ea(i)]));
  return { options: a, nameById: r, isLoading: t.isLoading };
}
function It() {
  var s, a, r;
  const t = (r = (a = (s = window == null ? void 0 : window.apya) == null ? void 0 : s.platform) == null ? void 0 : a.tasks) == null ? void 0 : r.task;
  return t || null;
}
function tr(t) {
  const s = It();
  return s ? Promise.resolve(s.getFeatureAssignments(t)) : Promise.reject(new Error("ABP görev servisi yüklenmedi."));
}
function Ka(t) {
  const s = ie(), a = ["task-features", t], r = H({
    queryKey: a,
    queryFn: () => tr(t),
    enabled: !!t,
    staleTime: 3e4,
    meta: { persist: !1 },
    retry: !1
  }), o = () => s.invalidateQueries({ queryKey: a }), i = ae({
    mutationFn: (l) => Promise.resolve(It().addFeature(t, l)),
    onSuccess: o
  }), n = ae({
    mutationFn: (l) => Promise.resolve(It().removeFeature(t, l)),
    onSuccess: o
  });
  return {
    assignedCodes: r.data ?? [],
    isLoading: r.isLoading,
    addFeature: i.mutateAsync,
    removeFeature: n.mutateAsync,
    mutatingCode: i.variables ?? n.variables ?? null,
    isMutating: i.isPending || n.isPending
  };
}
function Ze(t) {
  var r, o;
  const s = (o = (r = window == null ? void 0 : window.abp) == null ? void 0 : r.currentUser) == null ? void 0 : o.id, a = !!(s && ((t == null ? void 0 : t.creatorId) === s || (t == null ? void 0 : t.assigneeId) === s)) || ne("Platform.Projects.ManageTeam");
  return {
    canManage: a,
    canEdit: a && ne("Platform.Tasks.Edit"),
    canChangeStatus: a && ne("Platform.Tasks.ChangeStatus"),
    canDelete: a && ne("Platform.Tasks.Delete")
  };
}
const Ma = "rounded-2xl border border-subtle bg-surface-base shadow-xs", Te = `${Ma} overflow-hidden`;
function Xe({ title: t, badge: s, action: a }) {
  return /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-3 px-4 py-3.5 border-b border-subtle", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5 min-w-0", children: [
      /* @__PURE__ */ e.jsx("span", { className: "text-[13px] font-bold text-text-primary truncate", children: t }),
      s
    ] }),
    a
  ] });
}
function Ra({ children: t, tone: s = "positive" }) {
  const a = s === "positive" ? "bg-success-subtle text-success" : "bg-neutral-subtle text-text-secondary";
  return /* @__PURE__ */ e.jsx("span", { className: `flex shrink-0 items-center h-[22px] px-[9px] rounded-full font-mono text-[11px] font-bold ${a}`, children: t });
}
function De({ children: t, bg: s, fg: a }) {
  return /* @__PURE__ */ e.jsx("span", { className: `flex shrink-0 items-center h-[22px] px-[9px] rounded-[7px] text-[10.5px] font-bold ${s} ${a}`, children: t });
}
function be({ icon: t, title: s, description: a }) {
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col items-center gap-2 px-6 py-10 text-center", children: [
    /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${t} text-xl text-text-tertiary` }),
    /* @__PURE__ */ e.jsx("span", { className: "text-[13px] font-semibold text-text-primary", children: s }),
    a && /* @__PURE__ */ e.jsx("span", { className: "text-[12px] leading-[1.55] text-text-tertiary max-w-[420px]", children: a })
  ] });
}
function yt({ name: t, size: s = 24 }) {
  return /* @__PURE__ */ e.jsx(
    "span",
    {
      className: "flex shrink-0 items-center justify-center rounded-full text-[color:var(--apya-avatar-fg)] font-bold",
      style: { height: s, width: s, background: tt(t), fontSize: s * 0.4 },
      title: t || void 0,
      children: et(t)
    }
  );
}
const Ge = (t) => t ? new Intl.DateTimeFormat("tr-TR", { day: "2-digit", month: "2-digit" }).format(new Date(t)) : "—", mt = (t) => t ? new Intl.DateTimeFormat("tr-TR", {
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
  hour: "2-digit",
  minute: "2-digit"
}).format(new Date(t)) : "";
function qa(t) {
  return t ? t < 1024 ? `${t} B` : t < 1024 * 1024 ? `${Math.round(t / 1024)} KB` : `${(t / 1024 / 1024).toLocaleString("tr-TR", { minimumFractionDigits: 1, maximumFractionDigits: 1 })} MB` : "0 KB";
}
function vt(t) {
  const s = Math.max(0, Math.floor(t || 0)), a = Math.floor(s / 3600), r = Math.floor(s % 3600 / 60);
  return !a && !r ? `${s}sn` : a ? r ? `${a}s ${r}dk` : `${a}s` : `${r}dk`;
}
function ar(t) {
  const s = Math.max(0, Math.floor(t || 0)), a = (r) => String(r).padStart(2, "0");
  return `${a(Math.floor(s / 3600))}:${a(Math.floor(s / 60) % 60)}:${a(s % 60)}`;
}
const ke = {
  pdf: { icon: "fa-file-pdf", bg: "bg-negative-subtle", fg: "text-negative" },
  image: { icon: "fa-image", bg: "bg-primary-subtle", fg: "text-primary" },
  doc: { icon: "fa-file-word", bg: "bg-primary-subtle", fg: "text-primary" },
  sheet: { icon: "fa-file-excel", bg: "bg-success-subtle", fg: "text-success" },
  code: { icon: "fa-file-code", bg: "bg-success-subtle", fg: "text-success" },
  zip: { icon: "fa-file-zipper", bg: "bg-warning-subtle", fg: "text-warning" },
  other: { icon: "fa-file", bg: "bg-neutral-subtle", fg: "text-text-secondary" }
}, ta = (t = "") => Ga(t) === ke.image;
function Ga(t = "") {
  var a;
  const s = ((a = t.split(".").pop()) == null ? void 0 : a.toLowerCase()) ?? "";
  return s === "pdf" ? ke.pdf : ["png", "jpg", "jpeg", "gif", "webp", "svg", "bmp"].includes(s) ? ke.image : ["doc", "docx", "odt", "rtf", "txt"].includes(s) ? ke.doc : ["xls", "xlsx", "csv", "ods"].includes(s) ? ke.sheet : ["json", "js", "ts", "cs", "xml", "yml", "yaml", "sql"].includes(s) ? ke.code : ["zip", "rar", "7z", "tar", "gz"].includes(s) ? ke.zip : ke.other;
}
function sr({ taskId: t, task: s, onOpenSubtask: a }) {
  const [r, o] = p.useState(""), [i, n] = p.useState(!1), l = ie(), d = (s == null ? void 0 : s.subTasks) ?? [], u = d.filter((h) => h.status === 4).length, b = () => l.invalidateQueries({ queryKey: ["task-detail", t] }), f = async () => {
    const h = r.trim();
    if (h) {
      n(!0);
      try {
        await Promise.resolve(window.apya.platform.tasks.task.create({
          title: h,
          startDate: (/* @__PURE__ */ new Date()).toISOString().slice(0, 10),
          parentTaskId: t,
          projectId: s == null ? void 0 : s.projectId
        })), o(""), await b();
      } catch (m) {
        F(m, "Alt görev eklenemedi.");
      } finally {
        n(!1);
      }
    }
  }, x = async (h, m) => {
    h.stopPropagation();
    try {
      await Promise.resolve(window.apya.platform.tasks.task.updateStatus(m.id, m.status === 4 ? 1 : 4)), await b();
    } catch (j) {
      F(j, "Alt görev durumu güncellenemedi.");
    }
  };
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-3.5", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-3 flex-wrap", children: [
      /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-3", children: [
        /* @__PURE__ */ e.jsx("h2", { className: "m-0 text-[14px] font-bold text-text-primary", children: "Alt görevler" }),
        d.length > 0 && /* @__PURE__ */ e.jsxs(Ra, { children: [
          u,
          "/",
          d.length
        ] })
      ] }),
      /* @__PURE__ */ e.jsxs(
        "button",
        {
          type: "button",
          onClick: f,
          disabled: i || !r.trim(),
          className: `flex items-center gap-2 h-[34px] px-3.5 rounded-[10px] text-white text-[12.5px] font-bold shadow-sm ${i || !r.trim() ? "bg-border-strong cursor-not-allowed" : "bg-primary hover:bg-primary-hover cursor-pointer"}`,
          children: [
            /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-plus text-[11px]" }),
            "Alt görev ekle"
          ]
        }
      )
    ] }),
    /* @__PURE__ */ e.jsxs("div", { className: Te, children: [
      d.map((h) => {
        const m = ge(h.status), j = h.status === 4, y = Ze(h).canChangeStatus;
        return /* @__PURE__ */ e.jsxs(
          "div",
          {
            role: "button",
            tabIndex: 0,
            onClick: () => a == null ? void 0 : a(h.id, h.title),
            onKeyDown: (N) => {
              N.key === "Enter" && (a == null || a(h.id, h.title));
            },
            className: "flex items-center gap-3.5 px-4 py-3.5 border-t border-subtle first:border-t-0 hover:bg-surface-raised cursor-pointer",
            children: [
              /* @__PURE__ */ e.jsx(
                "button",
                {
                  type: "button",
                  "aria-label": j ? `${h.title} tamamlandı işaretini kaldır` : `${h.title} tamamlandı işaretle`,
                  onClick: (N) => x(N, h),
                  disabled: !y,
                  className: `flex shrink-0 items-center justify-center h-[19px] w-[19px] p-0 rounded-md border-[1.5px] text-white ${y ? "cursor-pointer" : "cursor-default"} ${j ? "bg-success border-success" : "bg-transparent border-strong"}`,
                  children: j && /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-check text-[9px]" })
                }
              ),
              /* @__PURE__ */ e.jsx("span", { className: "shrink-0 font-mono text-[10.5px] font-bold text-text-tertiary", children: h.code }),
              /* @__PURE__ */ e.jsx("span", { className: `flex-1 min-w-0 truncate text-[13px] font-semibold ${j ? "line-through text-text-tertiary" : "text-text-primary"}`, children: h.title }),
              /* @__PURE__ */ e.jsx(De, { bg: m.bg, fg: m.fg, children: m.label }),
              /* @__PURE__ */ e.jsx("span", { className: "shrink-0 font-mono text-[11px] text-text-tertiary lt-860:hidden", children: Ge(h.dueDate) }),
              /* @__PURE__ */ e.jsx(yt, { name: h.assigneeName }),
              /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-chevron-right shrink-0 text-[10px] text-text-tertiary" })
            ]
          },
          h.id
        );
      }),
      /* @__PURE__ */ e.jsx("div", { className: "px-4 py-3 border-t border-subtle first:border-t-0", children: /* @__PURE__ */ e.jsx(
        "input",
        {
          type: "text",
          value: r,
          onChange: (h) => o(h.target.value),
          onKeyDown: (h) => {
            h.key === "Enter" && f();
          },
          disabled: i,
          placeholder: "Yeni alt görev başlığı",
          className: "w-full h-9 px-3 rounded-[10px] border border-dashed border-strong bg-transparent text-text-primary text-[12.5px] focus:border-solid focus:border-focus focus:bg-surface-base focus:shadow-focus focus:outline-none"
        }
      ) })
    ] }),
    d.length === 0 && /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[12.5px] text-text-tertiary", children: "Henüz alt görev yok." })
  ] });
}
function Ya() {
  var s, a, r;
  const t = (r = (a = (s = window == null ? void 0 : window.apya) == null ? void 0 : s.platform) == null ? void 0 : a.tasks) == null ? void 0 : r.task;
  return t || null;
}
function rr(t) {
  const s = Ya();
  return s ? Promise.resolve(s.getAttachments(t)) : Promise.reject(new Error("ABP görev servisi yüklenmedi."));
}
async function nr(t, s) {
  const a = new FormData();
  a.append("file", s);
  const r = {}, o = Ds();
  o && (r.RequestVerificationToken = o);
  const i = await fetch(`/api/tasks/attachments/upload/${t}`, {
    method: "POST",
    credentials: "include",
    headers: r,
    body: a
  });
  let n = null;
  try {
    n = await i.json();
  } catch {
  }
  if (!i.ok || (n == null ? void 0 : n.success) === !1)
    throw new Error((n == null ? void 0 : n.error) || "Dosya yüklenemedi.");
  return n;
}
function gt(t, { enabled: s = !0 } = {}) {
  const a = ie(), r = ["task-attachments", t], o = H({
    queryKey: r,
    queryFn: () => rr(t),
    enabled: !!t && s,
    staleTime: 3e4,
    meta: { persist: !1 },
    retry: !1
  }), i = () => a.invalidateQueries({ queryKey: r }), n = ae({
    mutationFn: (d) => nr(t, d),
    onSuccess: i
  }), l = ae({
    mutationFn: (d) => Promise.resolve(Ya().deleteAttachment(d)),
    onSuccess: i
  });
  return {
    attachments: o.data ?? [],
    isLoading: o.isLoading,
    upload: n.mutateAsync,
    remove: l.mutateAsync,
    isUploading: n.isPending
  };
}
function ir({ taskId: t, readOnly: s = !1 }) {
  var y, N;
  const { attachments: a, upload: r, remove: o, isUploading: i } = gt(t), n = ie(), l = p.useRef(null), [d, u] = p.useState(!1), b = ne("Platform.Tasks.ShareExternally"), f = (N = (y = window == null ? void 0 : window.abp) == null ? void 0 : y.currentUser) == null ? void 0 : N.id, x = (c) => !s || ne("Platform.Tasks.Edit") && !!f && c.creatorId === f, h = async (c, g) => {
    try {
      await window.apya.platform.tasks.taskShare.setAttachmentGuestVisibility(c, g), n.invalidateQueries({ queryKey: ["task-attachments", t] });
    } catch (T) {
      F(T, "Görünürlük değiştirilemedi.");
    }
  }, m = async (c) => {
    var g, T, $;
    if (c)
      try {
        await r(c), ($ = (T = (g = window == null ? void 0 : window.abp) == null ? void 0 : g.notify) == null ? void 0 : T.success) == null || $.call(T, "Dosya yüklendi.");
      } catch (M) {
        F(M, "Dosya yüklenemedi.");
      } finally {
        l.current && (l.current.value = "");
      }
  }, j = async (c, g) => {
    try {
      await o(c);
    } catch (T) {
      F(T, `${g} silinemedi.`);
    }
  };
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-3.5", children: [
    /* @__PURE__ */ e.jsx(
      "input",
      {
        ref: l,
        type: "file",
        className: "hidden",
        onChange: (c) => {
          var g;
          return m((g = c.target.files) == null ? void 0 : g[0]);
        },
        disabled: i
      }
    ),
    a.length === 0 ? /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[12.5px] text-text-tertiary", children: "Henüz dosya yüklenmemiş." }) : /* @__PURE__ */ e.jsx("div", { className: "grid grid-cols-[repeat(auto-fill,minmax(210px,1fr))] gap-3", children: a.map((c) => {
      const g = Ga(c.fileName);
      return /* @__PURE__ */ e.jsxs(
        "div",
        {
          className: "flex flex-col gap-2.5 p-3.5 rounded-[14px] border border-subtle bg-surface-base shadow-xs hover:border-focus hover:shadow-md",
          children: [
            /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5", children: [
              /* @__PURE__ */ e.jsx("span", { className: `flex shrink-0 items-center justify-center h-[38px] w-[38px] rounded-[10px] ${g.bg} ${g.fg}`, children: /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${g.icon} text-[15px]` }) }),
              /* @__PURE__ */ e.jsxs("div", { className: "min-w-0 flex-1", children: [
                /* @__PURE__ */ e.jsx("div", { className: "truncate text-[12.5px] font-bold text-text-primary", title: c.fileName, children: c.fileName }),
                /* @__PURE__ */ e.jsx("div", { className: "font-mono text-[11px] text-text-tertiary", children: qa(c.fileSize) })
              ] })
            ] }),
            b && !c.isGuestUpload && /* @__PURE__ */ e.jsxs("label", { className: "flex items-center gap-1.5 text-[11px] text-text-tertiary cursor-pointer", children: [
              /* @__PURE__ */ e.jsx(
                "input",
                {
                  type: "checkbox",
                  checked: !!c.isVisibleToGuests,
                  onChange: (T) => h(c.id, T.target.checked)
                }
              ),
              "Dış paylaşımda görünsün"
            ] }),
            /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-2 pt-2.5 border-t border-subtle", children: [
              /* @__PURE__ */ e.jsxs("span", { className: "truncate text-[11px] text-text-tertiary", children: [
                c.uploaderName,
                c.isGuestUpload ? " · dış" : ""
              ] }),
              /* @__PURE__ */ e.jsxs("div", { className: "flex gap-1 shrink-0", children: [
                /* @__PURE__ */ e.jsx(
                  "a",
                  {
                    href: c.downloadUrl,
                    target: "_blank",
                    rel: "noreferrer",
                    title: "İndir",
                    "aria-label": `${c.fileName} dosyasini indir`,
                    className: "flex items-center justify-center h-[26px] w-[26px] rounded-[7px] text-text-tertiary hover:bg-primary-subtle hover:text-primary",
                    children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-download text-[11px]" })
                  }
                ),
                x(c) && /* @__PURE__ */ e.jsx(
                  "button",
                  {
                    type: "button",
                    title: "Sil",
                    "aria-label": `${c.fileName} dosyasini sil`,
                    onClick: () => j(c.id, c.fileName),
                    className: "flex items-center justify-center h-[26px] w-[26px] rounded-[7px] text-text-tertiary hover:bg-negative-subtle hover:text-negative cursor-pointer",
                    children: /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-trash-can text-[11px]" })
                  }
                )
              ] })
            ] })
          ]
        },
        c.id
      );
    }) }),
    /* @__PURE__ */ e.jsxs(
      "div",
      {
        role: "button",
        tabIndex: 0,
        onClick: () => {
          var c;
          return (c = l.current) == null ? void 0 : c.click();
        },
        onKeyDown: (c) => {
          var g;
          c.key === "Enter" && ((g = l.current) == null || g.click());
        },
        onDragOver: (c) => {
          c.preventDefault(), d || u(!0);
        },
        onDragLeave: () => u(!1),
        onDrop: (c) => {
          var g, T;
          c.preventDefault(), u(!1), m((T = (g = c.dataTransfer) == null ? void 0 : g.files) == null ? void 0 : T[0]);
        },
        className: `flex flex-col items-center justify-center gap-2.5 p-[34px] rounded-2xl border-2 border-dashed cursor-pointer transition-colors duration-fast ${d ? "border-focus bg-primary-subtle" : "border-strong bg-surface-base"}`,
        children: [
          /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${i ? "fa-circle-notch fa-spin" : "fa-cloud-arrow-up"} text-[26px] ${d ? "text-primary" : "text-text-tertiary"}` }),
          /* @__PURE__ */ e.jsx("span", { className: "text-[13.5px] font-bold text-text-primary", children: i ? "Yükleniyor…" : d ? "Bırakın, yükleyelim" : "Dosyaları buraya sürükleyin veya tıklayın" }),
          /* @__PURE__ */ e.jsx("span", { className: "text-[12px] text-text-tertiary", children: "PNG, PDF, DOCX · max 25MB" })
        ]
      }
    )
  ] });
}
function dt() {
  var s, a, r;
  const t = (r = (a = (s = window == null ? void 0 : window.apya) == null ? void 0 : s.platform) == null ? void 0 : a.tasks) == null ? void 0 : r.task;
  return t || null;
}
function lr(t) {
  const s = dt();
  return s ? Promise.resolve(s.getChecklistItems(t)) : Promise.reject(new Error("ABP görev servisi yüklenmedi."));
}
function Yt(t) {
  const s = ie(), a = ["task-checklist", t], r = H({
    queryKey: a,
    queryFn: () => lr(t),
    enabled: !!t,
    staleTime: 3e4,
    /* toggleChecklistItem ters çevirir; bayat gösterim yanlış yöne yazar (proje
       konsolu paneli aynı maddeyi React Query dışından değiştiriyor). */
    meta: { persist: !1 },
    retry: !1
  }), o = () => s.invalidateQueries({ queryKey: a }), i = ae({
    mutationFn: (d) => Promise.resolve(dt().addChecklistItem(t, d)),
    onSuccess: o
  }), n = ae({
    mutationFn: (d) => Promise.resolve(dt().toggleChecklistItem(d)),
    onSuccess: o
  }), l = ae({
    mutationFn: (d) => Promise.resolve(dt().deleteChecklistItem(d)),
    onSuccess: o
  });
  return {
    items: r.data ?? [],
    isLoading: r.isLoading,
    addItem: i.mutateAsync,
    toggleItem: n.mutateAsync,
    removeItem: l.mutateAsync
  };
}
function or({ taskId: t, readOnly: s = !1 }) {
  const { items: a, isLoading: r, addItem: o, toggleItem: i, removeItem: n } = Yt(t), [l, d] = p.useState(""), u = a.filter((x) => x.isDone).length, b = a.length ? Math.round(u / a.length * 100) : 0, f = async () => {
    const x = l.trim();
    if (!(!x || !t)) {
      d("");
      try {
        await o(x);
      } catch (h) {
        d(x), F(h, "Madde eklenemedi.");
      }
    }
  };
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col rounded-2xl border border-subtle bg-surface-base p-[18px] shadow-xs", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-3", children: [
      /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5", children: [
        /* @__PURE__ */ e.jsx("h2", { className: "m-0 text-[13.5px] font-bold text-text-primary", children: "Kontrol listesi" }),
        /* @__PURE__ */ e.jsxs("span", { className: "flex items-center h-5 px-2 rounded-full bg-neutral-subtle text-text-secondary font-mono text-[11px] font-bold", children: [
          u,
          "/",
          a.length
        ] })
      ] }),
      /* @__PURE__ */ e.jsxs("span", { className: "font-mono text-[11px] font-bold text-text-tertiary", children: [
        "%",
        b
      ] })
    ] }),
    /* @__PURE__ */ e.jsx("div", { className: "h-1.5 mt-3.5 mb-2 rounded-full bg-neutral-subtle overflow-hidden", children: /* @__PURE__ */ e.jsx(
      "div",
      {
        className: "h-full rounded-full bg-success transition-[width] duration-300 ease-[cubic-bezier(.16,1,.3,1)]",
        style: { width: `${b}%` }
      }
    ) }),
    /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-1", children: [
      r && a.length === 0 && /* @__PURE__ */ e.jsx("p", { className: "m-0 py-2 text-[12.5px] text-text-tertiary", children: "Yükleniyor…" }),
      !r && a.length === 0 && /* @__PURE__ */ e.jsx("p", { className: "m-0 py-2 text-[12.5px] text-text-tertiary", children: s ? "Henüz madde yok." : "Henüz madde yok. Aşağıdan ilk maddeyi ekleyin." }),
      a.map((x) => /* @__PURE__ */ e.jsxs("div", { className: "group flex items-center gap-[11px] px-2 py-[7px] rounded-[9px] hover:bg-surface-raised", children: [
        /* @__PURE__ */ e.jsx(
          "button",
          {
            type: "button",
            disabled: s,
            "aria-label": x.isDone ? "Tamamlandı işaretini kaldır" : "Tamamlandı işaretle",
            onClick: () => i(x.id).catch((h) => F(h, "Durum güncellenemedi.")),
            className: `flex shrink-0 items-center justify-center h-[18px] w-[18px] p-0 rounded-[5px] border-[1.5px] text-white ${s ? "cursor-default" : "cursor-pointer"} transition-colors duration-fast ${x.isDone ? "bg-success border-success" : "bg-transparent border-strong"}`,
            children: x.isDone && /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-check text-[9px]" })
          }
        ),
        /* @__PURE__ */ e.jsx("span", { className: `flex-1 min-w-0 text-[13px] ${x.isDone ? "line-through text-text-tertiary font-medium" : "text-text-primary font-semibold"}`, children: x.text }),
        !s && /* @__PURE__ */ e.jsx(
          "button",
          {
            type: "button",
            title: "Sil",
            "aria-label": `${x.text} maddesini sil`,
            onClick: () => n(x.id).catch((h) => F(h, "Madde silinemedi.")),
            className: "flex shrink-0 items-center justify-center h-[26px] w-[26px] rounded-[7px] text-text-tertiary opacity-0 group-hover:opacity-100 hover:bg-negative-subtle hover:text-negative cursor-pointer",
            children: /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-trash-can text-[11px]" })
          }
        )
      ] }, x.id)),
      !s && /* @__PURE__ */ e.jsx(
        "input",
        {
          type: "text",
          value: l,
          onChange: (x) => d(x.target.value),
          onKeyDown: (x) => {
            x.key === "Enter" && f();
          },
          placeholder: "Yeni madde yaz ve Enter'a bas…",
          "aria-label": "Yeni kontrol listesi maddesi",
          className: "h-9 mt-1.5 px-3 rounded-[10px] border border-dashed border-strong bg-transparent text-text-primary text-[12.5px] focus:border-solid focus:border-focus focus:bg-surface-base focus:shadow-focus focus:outline-none"
        }
      )
    ] })
  ] });
}
function cr({ taskId: t, task: s }) {
  const [a, r] = p.useState(""), [o, i] = p.useState(null), [n, l] = p.useState(""), [d, u] = p.useState(!1), b = ie(), f = (s == null ? void 0 : s.comments) ?? [], x = async (m) => {
    var j, y, N;
    if (m == null || m.preventDefault(), !(!a.trim() || d)) {
      u(!0);
      try {
        await Promise.resolve(
          window.apya.platform.tasks.task.addComment(t, a.trim())
        ), r(""), b.invalidateQueries({ queryKey: ["task-detail", t] }), (N = (y = (j = window == null ? void 0 : window.abp) == null ? void 0 : j.notify) == null ? void 0 : y.success) == null || N.call(y, "Yorum eklendi.");
      } catch (c) {
        F(c, "Yorum eklenemedi.");
      } finally {
        u(!1);
      }
    }
  }, h = async (m) => {
    var j, y, N;
    if (!(!n.trim() || d)) {
      u(!0);
      try {
        await Promise.resolve(
          window.apya.platform.tasks.task.replyToComment(m, n.trim())
        ), l(""), i(null), b.invalidateQueries({ queryKey: ["task-detail", t] }), (N = (y = (j = window == null ? void 0 : window.abp) == null ? void 0 : j.notify) == null ? void 0 : y.success) == null || N.call(y, "Yanıt eklendi.");
      } catch (c) {
        F(c, "Yanıt eklenemedi.");
      } finally {
        u(!1);
      }
    }
  };
  return /* @__PURE__ */ e.jsxs("div", { className: "space-y-4", children: [
    /* @__PURE__ */ e.jsxs("form", { onSubmit: x, className: "rounded-lg border border-default p-3 bg-surface-base", children: [
      /* @__PURE__ */ e.jsx(
        "textarea",
        {
          rows: 3,
          value: a,
          onChange: (m) => r(m.target.value),
          placeholder: "Bir yorum veya güncelleme yazın...",
          className: "w-full resize-none rounded-md border border-subtle bg-surface-elevated p-2 text-sm text-text-primary focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-border-focus"
        }
      ),
      /* @__PURE__ */ e.jsx("div", { className: "mt-2 flex justify-end", children: /* @__PURE__ */ e.jsx(
        re,
        {
          type: "submit",
          variant: "primary",
          disabled: !a.trim() || d,
          isLoading: d,
          children: "Yorum Gönder"
        }
      ) })
    ] }),
    f.length === 0 ? /* @__PURE__ */ e.jsx("div", { className: "py-8 text-center text-sm text-text-tertiary", children: "Henüz yorum yapılmamış. İlk yorumu siz yazın!" }) : /* @__PURE__ */ e.jsx("div", { className: "space-y-3", children: f.map((m) => /* @__PURE__ */ e.jsxs("div", { className: "rounded-lg border border-subtle p-3 bg-surface-elevated space-y-2", children: [
      /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between text-xs text-text-secondary", children: [
        /* @__PURE__ */ e.jsx("span", { className: "font-semibold text-text-primary", children: m.creatorUserName || m.creatorName || "Kullanıcı" }),
        /* @__PURE__ */ e.jsx("span", { children: m.creationTime ? new Date(m.creationTime).toLocaleString("tr-TR") : "" })
      ] }),
      /* @__PURE__ */ e.jsx("p", { className: "text-sm text-text-primary whitespace-pre-wrap", children: m.text }),
      /* @__PURE__ */ e.jsx("div", { className: "flex justify-end", children: /* @__PURE__ */ e.jsx(
        re,
        {
          variant: "ghost",
          size: "sm",
          onClick: () => i(o === m.id ? null : m.id),
          children: "Yanıtla"
        }
      ) }),
      o === m.id && /* @__PURE__ */ e.jsxs("div", { className: "mt-2 pl-4 border-l-2 border-border-default space-y-2", children: [
        /* @__PURE__ */ e.jsx(
          "textarea",
          {
            rows: 2,
            value: n,
            onChange: (j) => l(j.target.value),
            placeholder: "Yanıtınızı yazın...",
            className: "w-full resize-none rounded-md border border-subtle bg-surface-base p-2 text-xs text-text-primary focus-visible:outline-none"
          }
        ),
        /* @__PURE__ */ e.jsxs("div", { className: "flex justify-end gap-2", children: [
          /* @__PURE__ */ e.jsx(re, { variant: "ghost", size: "sm", onClick: () => i(null), children: "İptal" }),
          /* @__PURE__ */ e.jsx(re, { variant: "primary", size: "sm", disabled: !n.trim() || d, onClick: () => h(m.id), children: "Gönder" })
        ] })
      ] }),
      m.replies && m.replies.length > 0 && /* @__PURE__ */ e.jsx("div", { className: "mt-3 pl-4 border-l-2 border-border-subtle space-y-2", children: m.replies.map((j) => /* @__PURE__ */ e.jsxs("div", { className: "rounded bg-surface-base p-2 space-y-1", children: [
        /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between text-xs text-text-tertiary", children: [
          /* @__PURE__ */ e.jsx("span", { className: "font-medium text-text-secondary", children: j.creatorUserName || j.creatorName || "Kullanıcı" }),
          /* @__PURE__ */ e.jsx("span", { children: j.creationTime ? new Date(j.creationTime).toLocaleString("tr-TR") : "" })
        ] }),
        /* @__PURE__ */ e.jsx("p", { className: "text-xs text-text-primary", children: j.text })
      ] }, j.id)) })
    ] }, m.id)) })
  ] });
}
function jt() {
  var t, s, a;
  return ((a = (s = (t = window == null ? void 0 : window.apya) == null ? void 0 : t.platform) == null ? void 0 : s.tasks) == null ? void 0 : a.taskShare) ?? null;
}
function dr(t) {
  const s = ie(), a = ["task-share-links", t], r = H({
    queryKey: a,
    queryFn: () => {
      const l = jt();
      return l ? Promise.resolve(l.getList(t)) : Promise.reject(new Error("Paylaşım servisi yüklenmedi."));
    },
    enabled: !!t,
    staleTime: 3e4,
    meta: { persist: !1 },
    retry: !1
  }), o = () => s.invalidateQueries({ queryKey: a }), i = ae({
    mutationFn: (l) => Promise.resolve(jt().create({ ...l, taskId: t })),
    onSuccess: o
  }), n = ae({
    mutationFn: (l) => Promise.resolve(jt().revoke(l)),
    onSuccess: o
  });
  return {
    links: r.data ?? [],
    /* isLoading DEĞİL isPending: kalıcı önbellek geri yüklenirken isLoading
       FALSE döner ama liste henüz yoktur; sekme o karede "henüz kimseyle
       paylaşılmadı" yazıyordu — paylaşımı olan görevde bile. */
    isPending: r.isPending,
    error: r.error,
    create: i.mutateAsync,
    revoke: n.mutateAsync,
    isCreating: i.isPending
  };
}
const aa = {
  recipientName: "",
  recipientEmail: "",
  lifetimeDays: 14,
  allowComment: !0,
  allowUpload: !0,
  allowDownload: !0
};
function xr(t) {
  return t ? new Date(t).toLocaleDateString("tr-TR") : "—";
}
function ur({ taskId: t }) {
  const { links: s, isPending: a, create: r, revoke: o, isCreating: i } = dr(t), [n, l] = p.useState(aa), [d, u] = p.useState(null);
  if (!ne("Platform.Tasks.ShareExternally"))
    return /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[12.5px] text-text-tertiary", children: "Görevi ekip dışıyla paylaşma yetkiniz yok." });
  const f = (y) => (N) => {
    const c = N.target.type === "checkbox" ? N.target.checked : N.target.value;
    l((g) => ({ ...g, [y]: c }));
  }, x = async (y) => {
    if (y.preventDefault(), !!n.recipientName.trim())
      try {
        const N = await r({
          ...n,
          recipientName: n.recipientName.trim(),
          // QA-41: boş e-posta "yok" demektir; "" gönderilirse sunucu doğrulaması reddeder.
          recipientEmail: n.recipientEmail.trim() || null,
          lifetimeDays: Number(n.lifetimeDays) || 14
        });
        u(N), l(aa);
      } catch (N) {
        F(N, "Paylaşım linki üretilemedi.");
      }
  }, h = (y) => `${window.location.origin}${y}`, m = (y) => {
    var N, c, g, T;
    (N = navigator.clipboard) == null || N.writeText(h(y)), (T = (g = (c = window == null ? void 0 : window.abp) == null ? void 0 : c.notify) == null ? void 0 : g.info) == null || T.call(g, "Bağlantı kopyalandı.");
  }, j = async (y) => {
    try {
      await o(y);
    } catch (N) {
      F(N, "Bağlantı iptal edilemedi.");
    }
  };
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-3.5", children: [
    d && /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-2 rounded-[14px] border border-focus bg-primary-subtle p-3.5", children: [
      /* @__PURE__ */ e.jsxs("div", { className: "text-[12.5px] font-bold text-text-primary", children: [
        "Bağlantı hazır — ",
        /* @__PURE__ */ e.jsx("span", { className: "font-normal", children: "şimdi kopyalayın, bir daha gösterilmeyecek." })
      ] }),
      /* @__PURE__ */ e.jsxs("div", { className: "flex flex-wrap items-center gap-2", children: [
        /* @__PURE__ */ e.jsx("code", { className: "min-w-0 flex-1 truncate rounded-[8px] bg-surface-base px-2.5 py-2 font-mono text-[11.5px] text-text-secondary", children: h(d.url) }),
        /* @__PURE__ */ e.jsx(
          "button",
          {
            type: "button",
            onClick: () => m(d.url),
            className: "rounded-[8px] bg-primary px-3 py-2 text-[12px] font-bold text-white cursor-pointer",
            children: "Kopyala"
          }
        ),
        /* @__PURE__ */ e.jsx(
          "button",
          {
            type: "button",
            onClick: () => u(null),
            className: "rounded-[8px] px-3 py-2 text-[12px] font-bold text-text-tertiary cursor-pointer hover:text-text-primary",
            children: "Kapat"
          }
        )
      ] })
    ] }),
    /* @__PURE__ */ e.jsxs("form", { onSubmit: x, className: "flex flex-col gap-2.5 rounded-[14px] border border-subtle bg-surface-base p-3.5", children: [
      /* @__PURE__ */ e.jsx("div", { className: "text-[12.5px] font-bold text-text-primary", children: "Yeni paylaşım bağlantısı" }),
      /* @__PURE__ */ e.jsxs("div", { className: "flex flex-wrap gap-2.5", children: [
        /* @__PURE__ */ e.jsx(
          "input",
          {
            type: "text",
            required: !0,
            value: n.recipientName,
            onChange: f("recipientName"),
            placeholder: "Kime? (ad soyad)",
            "aria-label": "Alıcının adı soyadı",
            className: "min-w-0 flex-[2_1_180px] rounded-[8px] border border-default bg-surface-raised px-2.5 py-2 text-[12.5px] text-text-primary"
          }
        ),
        /* @__PURE__ */ e.jsx(
          "input",
          {
            type: "email",
            value: n.recipientEmail,
            onChange: f("recipientEmail"),
            placeholder: "E-posta (isteğe bağlı)",
            "aria-label": "Alıcının e-postası (isteğe bağlı)",
            className: "min-w-0 flex-[2_1_180px] rounded-[8px] border border-default bg-surface-raised px-2.5 py-2 text-[12.5px] text-text-primary"
          }
        ),
        /* @__PURE__ */ e.jsxs("label", { className: "flex items-center gap-1.5 text-[12px] text-text-secondary", children: [
          /* @__PURE__ */ e.jsx(
            "input",
            {
              type: "number",
              min: "1",
              max: "90",
              value: n.lifetimeDays,
              onChange: f("lifetimeDays"),
              title: "Geçerlilik (gün)",
              "aria-label": "Geçerlilik süresi (gün)",
              className: "w-[72px] rounded-[8px] border border-default bg-surface-raised px-2.5 py-2 text-[12.5px] text-text-primary"
            }
          ),
          "gün geçerli"
        ] })
      ] }),
      /* @__PURE__ */ e.jsxs("div", { className: "flex flex-wrap gap-x-4 gap-y-1.5 text-[12px] text-text-secondary", children: [
        /* @__PURE__ */ e.jsxs("label", { className: "flex items-center gap-1.5 cursor-pointer", children: [
          /* @__PURE__ */ e.jsx("input", { type: "checkbox", checked: n.allowComment, onChange: f("allowComment") }),
          "Yorum yazabilsin"
        ] }),
        /* @__PURE__ */ e.jsxs("label", { className: "flex items-center gap-1.5 cursor-pointer", children: [
          /* @__PURE__ */ e.jsx("input", { type: "checkbox", checked: n.allowUpload, onChange: f("allowUpload") }),
          "Dosya yükleyebilsin"
        ] }),
        /* @__PURE__ */ e.jsxs("label", { className: "flex items-center gap-1.5 cursor-pointer", children: [
          /* @__PURE__ */ e.jsx("input", { type: "checkbox", checked: n.allowDownload, onChange: f("allowDownload") }),
          "Dosya indirebilsin"
        ] })
      ] }),
      /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-2", children: [
        /* @__PURE__ */ e.jsx("span", { className: "text-[11.5px] text-text-tertiary", children: "Bağlantı bu görevi ve alt görevlerini açar. Ekip içi yorumlar gösterilmez." }),
        /* @__PURE__ */ e.jsx(
          "button",
          {
            type: "submit",
            disabled: i,
            className: "shrink-0 rounded-[8px] bg-primary px-3.5 py-2 text-[12px] font-bold text-white cursor-pointer disabled:opacity-60",
            children: i ? "Üretiliyor…" : "Bağlantı üret"
          }
        )
      ] })
    ] }),
    a ? /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[12.5px] text-text-tertiary", children: "Yükleniyor…" }) : s.length === 0 ? /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[12.5px] text-text-tertiary", children: "Bu görev henüz kimseyle paylaşılmadı." }) : /* @__PURE__ */ e.jsx("div", { className: "flex flex-col gap-2", children: s.map((y) => /* @__PURE__ */ e.jsxs(
      "div",
      {
        className: "flex flex-wrap items-center justify-between gap-2 rounded-[14px] border border-subtle bg-surface-base p-3",
        children: [
          /* @__PURE__ */ e.jsxs("div", { className: "min-w-0", children: [
            /* @__PURE__ */ e.jsxs("div", { className: "truncate text-[12.5px] font-bold text-text-primary", children: [
              y.recipientName,
              y.recipientEmail ? /* @__PURE__ */ e.jsxs("span", { className: "font-normal text-text-tertiary", children: [
                " · ",
                y.recipientEmail
              ] }) : null
            ] }),
            /* @__PURE__ */ e.jsxs("div", { className: "text-[11.5px] text-text-tertiary", children: [
              y.isActive ? `${xr(y.expiresAt)} tarihine kadar geçerli` : y.revokedAt ? "İptal edildi" : "Süresi doldu",
              " · ",
              y.accessCount,
              " erişim",
              " · ",
              y.uploadCount,
              " dosya"
            ] })
          ] }),
          y.isActive && /* @__PURE__ */ e.jsx(
            "button",
            {
              type: "button",
              onClick: () => j(y.id),
              className: "shrink-0 rounded-[8px] px-3 py-1.5 text-[12px] font-bold text-text-negative cursor-pointer hover:bg-negative-subtle",
              children: "İptal et"
            }
          )
        ]
      },
      y.id
    )) })
  ] });
}
function mr({ task: t }) {
  var a;
  const s = [];
  return t != null && t.creationTime && s.push({
    id: "created",
    icon: "fa-plus",
    bg: "bg-success-subtle",
    fg: "text-success",
    actor: t.creatorUserName || t.creatorName || "Sistem / Kullanıcı",
    event: "görevi oluşturdu",
    time: mt(t.creationTime)
  }), t != null && t.lastModificationTime && s.push({
    id: "modified",
    icon: "fa-pen",
    bg: "bg-warning-subtle",
    fg: "text-warning",
    actor: t.lastModifierUserName || t.lastModifierName || "Kullanıcı",
    event: "görevi güncelledi",
    time: mt(t.lastModificationTime)
  }), (a = t == null ? void 0 : t.attachments) != null && a.length && s.push({
    id: "files",
    icon: "fa-paperclip",
    bg: "bg-primary-subtle",
    fg: "text-primary",
    actor: "Sistem",
    event: `${t.attachments.length} dosya eki mevcut`,
    time: ""
  }), /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-3.5", children: [
    /* @__PURE__ */ e.jsx("h4", { className: "m-0 text-[14px] font-bold text-text-primary", children: "Aktivite Zaman Çizelgesi" }),
    s.length === 0 ? /* @__PURE__ */ e.jsx("div", { className: "rounded-2xl border border-subtle bg-surface-base p-5 shadow-xs", children: /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[12.5px] text-text-tertiary", children: "Aktivite kaydı bulunamadı." }) }) : /* @__PURE__ */ e.jsx("div", { className: "rounded-2xl border border-subtle bg-surface-base p-5 shadow-xs", children: s.map((r, o) => {
      const i = o === s.length - 1;
      return /* @__PURE__ */ e.jsxs("div", { className: `flex items-start gap-3.5 ${i ? "" : "pb-[18px]"}`, children: [
        /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col items-center shrink-0 self-stretch", children: [
          /* @__PURE__ */ e.jsx("span", { className: `flex shrink-0 items-center justify-center h-7 w-7 rounded-full ${r.bg} ${r.fg}`, children: /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${r.icon} text-[11px]` }) }),
          !i && /* @__PURE__ */ e.jsx("span", { className: "flex-1 w-0.5 mt-1.5 rounded-sm bg-subtle" })
        ] }),
        /* @__PURE__ */ e.jsxs("div", { className: "flex-1 min-w-0 pt-1", children: [
          /* @__PURE__ */ e.jsxs("div", { className: "text-[12.5px] leading-[1.55] text-text-secondary", children: [
            /* @__PURE__ */ e.jsx("strong", { className: "font-bold text-text-primary", children: r.actor }),
            " ",
            r.event
          ] }),
          r.time && /* @__PURE__ */ e.jsx("div", { className: "mt-[3px] font-mono text-[10.5px] text-text-tertiary", children: r.time })
        ] })
      ] }, r.id);
    }) })
  ] });
}
const Be = (t) => t ? new Intl.DateTimeFormat("tr-TR", {
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
  hour: "2-digit",
  minute: "2-digit"
}).format(new Date(t)) : null;
function pr({ label: t, value: s, hint: a }) {
  return /* @__PURE__ */ e.jsxs("div", { className: "flex items-start justify-between gap-4 px-3.5 py-3", children: [
    /* @__PURE__ */ e.jsx("span", { className: "shrink-0 text-[12.5px] font-semibold text-text-secondary", children: t }),
    /* @__PURE__ */ e.jsxs("span", { className: "min-w-0 text-right", children: [
      /* @__PURE__ */ e.jsx("span", { className: "block text-[12.5px] font-bold text-text-primary break-words", children: s ?? "—" }),
      a && /* @__PURE__ */ e.jsx("span", { className: "block text-[11px] text-text-tertiary", children: a })
    ] })
  ] });
}
function fr(t, s) {
  return H({
    queryKey: ["task-history", t, s ?? null],
    queryFn: () => {
      var r, o, i;
      const a = (i = (o = (r = window == null ? void 0 : window.apya) == null ? void 0 : r.platform) == null ? void 0 : o.tasks) == null ? void 0 : i.task;
      return a ? Promise.resolve(a.getHistory(t)) : Promise.reject(new Error("ABP görev servisi yüklenmedi."));
    },
    enabled: !!t,
    meta: { persist: !1 }
  });
}
function hr({ entry: t }) {
  return /* @__PURE__ */ e.jsxs("li", { className: "flex flex-col gap-1 px-3.5 py-3", children: [
    /* @__PURE__ */ e.jsxs("span", { className: "text-[12px] text-text-tertiary", children: [
      /* @__PURE__ */ e.jsx("span", { className: "font-mono", children: Be(t.changeTime) }),
      t.changedBy ? ` · ${t.changedBy}` : "",
      t.kind !== "Güncellendi" ? ` · ${t.kind}` : ""
    ] }),
    t.changes.map((s, a) => /* @__PURE__ */ e.jsxs("span", { className: "text-[12.5px] text-text-primary", children: [
      /* @__PURE__ */ e.jsxs("span", { className: "font-semibold", children: [
        s.field,
        ":"
      ] }),
      " ",
      s.oldValue != null && /* @__PURE__ */ e.jsx("span", { className: "text-text-tertiary line-through", children: s.oldValue }),
      s.oldValue != null && " → ",
      /* @__PURE__ */ e.jsx("span", { className: "font-semibold", children: s.newValue ?? "—" })
    ] }, a))
  ] });
}
function br({ task: t = {}, nameById: s }) {
  const a = (n) => {
    var l;
    return n && ((l = s == null ? void 0 : s.get) == null ? void 0 : l.call(s, n)) || null;
  }, r = fr(t.id, t.lastModificationTime), o = r.data ?? [], i = [
    { label: "Görev kodu", value: t.code || "—" },
    {
      label: "Oluşturulma",
      value: Be(t.creationTime),
      hint: a(t.creatorId) ? `${a(t.creatorId)} tarafından` : null
    },
    {
      label: "Son güncelleme",
      value: Be(t.lastModificationTime) ?? "Henüz güncellenmedi",
      hint: a(t.lastModifierId) ? `${a(t.lastModifierId)} tarafından` : null
    },
    { label: "Planlanan başlangıç", value: Be(t.startDate) },
    { label: "Termin", value: Be(t.dueDate) }
  ];
  return t.completedDate && i.push({ label: "Tamamlanma", value: Be(t.completedDate) }), t.cancelledDate && i.push({
    label: "İptal",
    value: Be(t.cancelledDate),
    hint: t.cancelReason || null
  }), /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-3.5", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "overflow-hidden rounded-2xl border border-subtle bg-surface-base shadow-xs", children: [
      /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5 px-3.5 py-3 border-b border-subtle bg-surface-raised", children: [
        /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-clock-rotate-left text-[13px] text-text-tertiary" }),
        /* @__PURE__ */ e.jsx("h2", { className: "m-0 text-[13.5px] font-bold text-text-primary", children: "Kayıt bilgileri" })
      ] }),
      /* @__PURE__ */ e.jsx("div", { className: "divide-y divide-subtle", children: i.map((n) => /* @__PURE__ */ e.jsx(pr, { ...n }, n.label)) })
    ] }),
    /* @__PURE__ */ e.jsxs("div", { className: "overflow-hidden rounded-2xl border border-subtle bg-surface-base shadow-xs", children: [
      /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5 px-3.5 py-3 border-b border-subtle bg-surface-raised", children: [
        /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-list-ul text-[13px] text-text-tertiary" }),
        /* @__PURE__ */ e.jsx("h2", { className: "m-0 text-[13.5px] font-bold text-text-primary", children: "Değişiklik geçmişi" })
      ] }),
      r.isPending && /* @__PURE__ */ e.jsx("p", { className: "m-0 px-3.5 py-3 text-[12.5px] text-text-tertiary", children: "Yükleniyor…" }),
      r.isError && /* @__PURE__ */ e.jsx("p", { className: "m-0 px-3.5 py-3 text-[12.5px] text-text-tertiary", children: "Geçmiş yüklenemedi." }),
      r.isSuccess && !o.length && /* @__PURE__ */ e.jsx("p", { className: "m-0 px-3.5 py-3 text-[12.5px] text-text-tertiary", children: "Henüz kayıtlı değişiklik yok." }),
      o.length > 0 && /* @__PURE__ */ e.jsx("ul", { className: "m-0 p-0 list-none divide-y divide-subtle", children: o.map((n, l) => /* @__PURE__ */ e.jsx(hr, { entry: n }, l)) })
    ] })
  ] });
}
function yr(t) {
  var a, r, o;
  const s = (o = (r = (a = window == null ? void 0 : window.apya) == null ? void 0 : a.platform) == null ? void 0 : r.projectBudgets) == null ? void 0 : o.projectBudget;
  return s != null && s.getRecordFormLookup ? Promise.resolve(s.getRecordFormLookup(t)) : Promise.reject(new Error("Bütçe servisi yüklenmedi."));
}
function gr(t) {
  var o;
  const s = ne("Platform.Projects.ViewBudget"), a = H({
    queryKey: ["task-detail", "budget-lines", t],
    queryFn: () => yr(t),
    enabled: !!t && s,
    staleTime: 6e4,
    retry: !1
  }), r = ((o = a.data) == null ? void 0 : o.lines) ?? [];
  return {
    lines: r,
    options: r.map((i) => ({ value: i.id, label: i.code ? `${i.code} · ${i.name}` : i.name })),
    canViewBudget: s,
    isLoading: a.isLoading
  };
}
function pt(t) {
  var a, r;
  const s = (r = (a = window == null ? void 0 : window.abp) == null ? void 0 : a.ajax) == null ? void 0 : r.call(a, t);
  return s ? new Promise((o, i) => {
    s.done(o).fail(i);
  }) : Promise.reject(new Error("ABP köprüsü yüklenmedi."));
}
function ft(t, s = {}) {
  var o;
  const a = ((o = window == null ? void 0 : window.abp) == null ? void 0 : o.appPath) ?? "/", r = new URLSearchParams({ handler: t });
  return Object.entries(s).forEach(([i, n]) => {
    n != null && n !== "" && r.append(i, n);
  }), `${a}Documents/Matching?${r.toString()}`;
}
const _a = () => ne("Platform.Documents"), vr = () => ne("Platform.Documents.ManageMeta");
function jr(t) {
  const s = !!t && _a(), a = H({
    queryKey: ["task-detail", "expense-matches", t],
    queryFn: () => pt({ url: ft("Matches", { projectId: t }), type: "GET" }),
    enabled: s,
    staleTime: 6e4,
    meta: { persist: !1 },
    retry: !1
  }), r = /* @__PURE__ */ new Map();
  return (a.data ?? []).forEach((o) => {
    r.has(o.expenseId) || r.set(o.expenseId, []), r.get(o.expenseId).push(o);
  }), { byExpense: r, enabled: s, isLoading: a.isLoading };
}
function Nr(t, s) {
  const a = H({
    queryKey: ["task-detail", "expense-candidates", t],
    queryFn: () => pt({ url: ft("Candidates", { expenseId: t }), type: "GET" }),
    enabled: !!t && s && _a(),
    staleTime: 3e4,
    meta: { persist: !1 },
    retry: !1
  });
  return { candidates: a.data ?? [], isLoading: a.isLoading };
}
function wr(t) {
  const s = ie(), a = (i) => {
    s.invalidateQueries({ queryKey: ["task-detail", "expense-matches", t] }), s.invalidateQueries({ queryKey: ["task-detail", "expense-candidates", i] });
  }, r = ae({
    mutationFn: ({ documentFileId: i, expenseId: n, score: l }) => pt({
      url: ft("CreateMatch"),
      type: "POST",
      contentType: "application/json",
      data: JSON.stringify({ documentFileId: i, expenseId: n, score: l ?? 0 })
    }),
    onSuccess: (i, n) => a(n.expenseId)
  }), o = ae({
    mutationFn: ({ matchId: i }) => pt({ url: ft("RemoveMatch", { matchId: i }), type: "POST" }),
    onSuccess: (i, n) => a(n.expenseId)
  });
  return { link: r, unlink: o, isBusy: r.isPending || o.isPending };
}
function kr(t) {
  return t == null ? "—" : new Intl.NumberFormat("tr-TR", { style: "currency", currency: "TRY", minimumFractionDigits: 2 }).format(t);
}
function Cr({ expenseId: t, projectId: s, matches: a }) {
  const { candidates: r, isLoading: o } = Nr(t, !0), { link: i, unlink: n, isBusy: l } = wr(s), d = vr(), u = new Set(a.map((f) => f.documentFileId)), b = r.filter((f) => !u.has(f.documentFileId));
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-3 px-4 pb-3.5 pt-1 bg-surface-raised", children: [
    a.length > 0 && /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-1.5", children: [
      /* @__PURE__ */ e.jsx("span", { className: "text-[10.5px] font-bold uppercase tracking-[.07em] text-text-tertiary", children: "Bağlı evraklar" }),
      a.map((f) => /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5", children: [
        /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-paperclip text-[11px] text-text-tertiary" }),
        /* @__PURE__ */ e.jsx("span", { className: "flex-1 min-w-0 truncate text-[12px] text-text-primary", children: f.documentFileName }),
        f.annexNumber && /* @__PURE__ */ e.jsxs("span", { className: "shrink-0 font-mono text-[11px] text-text-tertiary", children: [
          "EK-",
          f.annexNumber
        ] }),
        d && /* @__PURE__ */ e.jsx(
          re,
          {
            type: "button",
            variant: "ghost",
            size: "sm",
            disabled: l,
            onClick: () => n.mutate(
              { matchId: f.id, expenseId: t },
              { onError: (x) => F(x, "Evrak bağı kaldırılamadı.") }
            ),
            children: "Kaldır"
          }
        )
      ] }, f.id))
    ] }),
    /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-1.5", children: [
      /* @__PURE__ */ e.jsx("span", { className: "text-[10.5px] font-bold uppercase tracking-[.07em] text-text-tertiary", children: "Aday evraklar" }),
      o && /* @__PURE__ */ e.jsx("span", { className: "text-[12px] text-text-tertiary", children: "Adaylar aranıyor…" }),
      !o && b.length === 0 && /* @__PURE__ */ e.jsx("span", { className: "text-[12px] text-text-tertiary", children: "Eşleşen aday yok. Evrak Belgeler modülünden yüklenip buradan bağlanır." }),
      b.map((f) => /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5", children: [
        /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-file-lines text-[11px] text-text-tertiary" }),
        /* @__PURE__ */ e.jsx("span", { className: "flex-1 min-w-0 truncate text-[12px] text-text-primary", children: f.displayName }),
        /* @__PURE__ */ e.jsxs("span", { className: "shrink-0 font-mono text-[11px] text-text-tertiary lt-860:hidden", children: [
          kr(f.amount),
          " · ",
          Ge(f.documentDate)
        ] }),
        /* @__PURE__ */ e.jsxs("span", { className: `shrink-0 font-mono text-[11px] font-bold ${f.isStrong ? "text-success" : "text-text-tertiary"}`, children: [
          "%",
          f.score
        ] }),
        d && /* @__PURE__ */ e.jsx(
          re,
          {
            type: "button",
            variant: "outline",
            size: "sm",
            disabled: l,
            onClick: () => i.mutate(
              { documentFileId: f.documentFileId, expenseId: t, score: f.score },
              { onError: (x) => F(x, "Evrak bağlanamadı.") }
            ),
            children: "Bağla"
          }
        )
      ] }, f.documentFileId))
    ] })
  ] });
}
function ye(t, s) {
  const a = s || "TRY";
  try {
    return new Intl.NumberFormat("tr-TR", { style: "currency", currency: a, minimumFractionDigits: 2 }).format(t || 0);
  } catch {
    return `${(t || 0).toLocaleString("tr-TR", { minimumFractionDigits: 2 })} ${a}`.trim();
  }
}
const Tr = ["pointerdown", "focusin", "focusout", "wheel", "touchmove"], Dr = (t) => t.stopPropagation();
function Sr(t, s, a, r) {
  var d, u, b, f, x, h, m;
  const o = (d = window == null ? void 0 : window.abp) == null ? void 0 : d.ModalManager;
  if (!o) {
    (f = (b = (u = window == null ? void 0 : window.abp) == null ? void 0 : u.notify) == null ? void 0 : b.error) == null || f.call(b, "Kayıt formu yüklenemedi."), r == null || r();
    return;
  }
  const i = ((x = window == null ? void 0 : window.abp) == null ? void 0 : x.appPath) ?? "/";
  (m = (h = document.activeElement) == null ? void 0 : h.blur) == null || m.call(h);
  const n = new o({ viewUrl: `${i}${t}?TaskId=${s}` });
  n.onResult(() => a == null ? void 0 : a()), n.onOpen(() => r == null ? void 0 : r()), n.open();
  const l = document.getElementById(n.getModalId());
  l && (l.setAttribute("data-apya-overlay", "abp-modal"), l.style.pointerEvents = "auto", Tr.forEach((j) => l.addEventListener(j, Dr, { passive: !0 }))), setTimeout(() => r == null ? void 0 : r(), 1e4);
}
function $r({ taskId: t }) {
  const s = ie(), [a, r] = p.useState(null), o = ne("Platform.Expenses.Create"), i = ne("Platform.Incomes.Create"), n = ne("Platform.Invoices.Create");
  if (!t || !o && !i && !n)
    return null;
  const l = () => s.invalidateQueries({ queryKey: ["task-detail", t] }), d = (u) => {
    a || (r(u), Sr(u, t, l, () => r((b) => b === u ? null : b)));
  };
  return /* @__PURE__ */ e.jsxs("div", { className: "flex shrink-0 items-center gap-2", children: [
    o && /* @__PURE__ */ e.jsxs(
      re,
      {
        type: "button",
        variant: "outline",
        size: "sm",
        isLoading: a === "Expenses/CreateModal",
        disabled: !!a,
        onClick: () => d("Expenses/CreateModal"),
        children: [
          /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-arrow-up text-[11px]" }),
          "Gider ekle"
        ]
      }
    ),
    i && /* @__PURE__ */ e.jsxs(
      re,
      {
        type: "button",
        variant: "outline",
        size: "sm",
        isLoading: a === "Incomes/CreateModal",
        disabled: !!a,
        onClick: () => d("Incomes/CreateModal"),
        children: [
          /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-arrow-down text-[11px]" }),
          "Gelir ekle"
        ]
      }
    ),
    n && /* @__PURE__ */ e.jsxs(
      re,
      {
        type: "button",
        variant: "outline",
        size: "sm",
        isLoading: a === "Invoices/CreateModal",
        disabled: !!a,
        onClick: () => d("Invoices/CreateModal"),
        children: [
          /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-file-invoice text-[11px]" }),
          "Fatura ekle"
        ]
      }
    )
  ] });
}
const sa = {
  0: { label: "Taslak", bg: "bg-neutral-subtle", fg: "text-text-secondary" },
  1: { label: "Gönderildi", bg: "bg-primary-subtle", fg: "text-primary" },
  2: { label: "Ödendi", bg: "bg-success-subtle", fg: "text-success" },
  3: { label: "İptal", bg: "bg-neutral-subtle", fg: "text-text-tertiary" },
  4: { label: "Gecikti", bg: "bg-negative-subtle", fg: "text-negative" }
};
function Pr({ invoices: t, action: s }) {
  return /* @__PURE__ */ e.jsxs("div", { className: Te, children: [
    /* @__PURE__ */ e.jsx(Xe, { title: "Faturalar", action: s }),
    t.map((a) => {
      const r = sa[a.status] ?? sa[0];
      return /* @__PURE__ */ e.jsxs(
        "div",
        {
          className: "flex items-center gap-3.5 px-4 py-3 border-t border-subtle first:border-t-0 hover:bg-surface-raised",
          children: [
            /* @__PURE__ */ e.jsx("span", { className: "flex shrink-0 items-center justify-center h-7 w-7 rounded-lg bg-neutral-subtle text-text-secondary", children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-file-invoice text-[11px]" }) }),
            /* @__PURE__ */ e.jsxs("span", { className: "flex-1 min-w-0 truncate text-[12.5px] font-semibold text-text-primary", children: [
              a.invoiceNumber || "Fatura",
              /* @__PURE__ */ e.jsx("span", { className: "ml-2 font-normal text-text-tertiary", children: a.direction === 1 ? "Alış" : "Satış" })
            ] }),
            /* @__PURE__ */ e.jsxs("span", { className: "shrink-0 font-mono text-[11px] text-text-tertiary lt-860:hidden", children: [
              "vade ",
              Ge(a.dueDate)
            ] }),
            /* @__PURE__ */ e.jsx(De, { bg: r.bg, fg: r.fg, children: r.label }),
            /* @__PURE__ */ e.jsx(
              "span",
              {
                className: "shrink-0 font-mono text-[12.5px] font-bold text-text-primary",
                style: { fontVariantNumeric: "tabular-nums" },
                children: ye(a.totalAmount, a.currency)
              }
            )
          ]
        },
        a.id
      );
    })
  ] });
}
function Er({ line: t, projectId: s, matches: a, docsEnabled: r }) {
  const [o, i] = p.useState(!1), n = t.kind === "income";
  return /* @__PURE__ */ e.jsxs("div", { className: "border-t border-subtle first:border-t-0", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-3.5 px-4 py-3 hover:bg-surface-raised", children: [
      /* @__PURE__ */ e.jsx("span", { className: "flex shrink-0 items-center justify-center h-7 w-7 rounded-lg bg-neutral-subtle text-text-secondary", children: /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${n ? "fa-arrow-down" : "fa-arrow-up"} text-[11px]` }) }),
      /* @__PURE__ */ e.jsx("span", { className: "flex-1 min-w-0 truncate text-[12.5px] font-semibold text-text-primary", children: t.title || (n ? "Gelir" : "Gider") }),
      r && /* @__PURE__ */ e.jsxs(
        re,
        {
          type: "button",
          variant: "ghost",
          size: "sm",
          "aria-expanded": o,
          onClick: () => i((l) => !l),
          children: [
            /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-paperclip text-[11px]" }),
            a.length > 0 ? `Evrak ${a.length}` : "Evrak"
          ]
        }
      ),
      /* @__PURE__ */ e.jsx("span", { className: "shrink-0 font-mono text-[11px] text-text-tertiary lt-860:hidden", children: Ge(t.date) }),
      n ? /* @__PURE__ */ e.jsx(De, { bg: "bg-success-subtle", fg: "text-success", children: "Gelir" }) : /* @__PURE__ */ e.jsx(De, { bg: "bg-warning-subtle", fg: "text-warning", children: "Gider" }),
      /* @__PURE__ */ e.jsxs(
        "span",
        {
          className: `shrink-0 font-mono text-[12.5px] font-bold ${n ? "text-success" : "text-text-primary"}`,
          style: { fontVariantNumeric: "tabular-nums" },
          children: [
            n ? "+" : "−",
            ye(t.amount, t.currency)
          ]
        }
      )
    ] }),
    r && o && /* @__PURE__ */ e.jsx(Cr, { expenseId: t.id, projectId: s, matches: a })
  ] });
}
function Nt({ label: t, value: s, tone: a, note: r }) {
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-1.5 p-4 rounded-[14px] border border-subtle bg-surface-base shadow-xs", children: [
    /* @__PURE__ */ e.jsx("span", { className: "text-[10.5px] font-bold uppercase tracking-[.07em] text-text-tertiary", children: t }),
    /* @__PURE__ */ e.jsx("span", { className: `font-mono text-[22px] font-bold tracking-[-.02em] ${a}`, style: { fontVariantNumeric: "tabular-nums" }, children: s }),
    r && /* @__PURE__ */ e.jsx("span", { className: "text-[11.5px] text-text-tertiary", children: r })
  ] });
}
function Br({ options: t, isLoading: s, lineId: a, planned: r, onField: o }) {
  return s ? null : t.length === 0 ? /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[12px] text-text-tertiary", children: "Bu projede bütçe kalemi tanımlı değil — kalemler Finans & Bütçe ekranından açılır." }) : /* @__PURE__ */ e.jsxs("div", { className: "grid grid-cols-[repeat(auto-fit,minmax(190px,1fr))] gap-3", children: [
    /* @__PURE__ */ e.jsxs("label", { className: "flex flex-col gap-1.5", children: [
      /* @__PURE__ */ e.jsx("span", { className: "text-[10.5px] font-bold uppercase tracking-[.07em] text-text-tertiary", children: "Bütçe kalemi" }),
      /* @__PURE__ */ e.jsx(
        Sa,
        {
          options: t,
          value: a ?? void 0,
          onChange: (i) => o("budgetLineId", i ?? null),
          placeholder: "Kalem seç",
          size: "sm"
        }
      )
    ] }),
    /* @__PURE__ */ e.jsxs("label", { className: "flex flex-col gap-1.5", children: [
      /* @__PURE__ */ e.jsx("span", { className: "text-[10.5px] font-bold uppercase tracking-[.07em] text-text-tertiary", children: "Görev bütçesi" }),
      /* @__PURE__ */ e.jsx(
        Ns,
        {
          value: r,
          onValueChange: (i) => o("plannedAmount", i),
          currency: "TRY",
          min: 0,
          size: "sm",
          disabled: !a
        }
      )
    ] })
  ] });
}
function Ir({ task: t, form: s, spentByCurrency: a, readOnly: r }) {
  const o = (s ? s.values.projectId : t == null ? void 0 : t.projectId) ?? null, { options: i, lines: n, canViewBudget: l, isLoading: d } = gr(o), u = !!s && !r && l && !!o, b = (s ? s.values.budgetLineId : t == null ? void 0 : t.budgetLineId) ?? null, f = (s ? s.values.plannedAmount : t == null ? void 0 : t.plannedAmount) ?? null;
  if (!u && (!b || f == null))
    return null;
  const x = n.find((T) => T.id === b), h = x ? x.remainingAmount : t == null ? void 0 : t.budgetLineRemaining, m = a, j = !!b && f != null, y = (f ?? 0) - m, N = f > 0 ? Math.round(m / f * 100) : 0, c = y < 0, g = () => {
    s.setField("budgetLineId", null), s.setField("plannedAmount", null);
  };
  return (
    /* Kırpmayan kart ŞART: kalem seçicisinin listesi kartın içine absolute
       konumlanır, TAB_CARD'ın overflow-hidden'ı onu alt kenarda keserdi. */
    /* @__PURE__ */ e.jsxs("div", { className: Ma, children: [
      /* @__PURE__ */ e.jsx(
        Xe,
        {
          title: "Bütçe bağı",
          action: u && b ? /* @__PURE__ */ e.jsx(re, { type: "button", variant: "ghost", size: "sm", onClick: g, children: "Bağı kaldır" }) : null
        }
      ),
      /* @__PURE__ */ e.jsxs("div", { className: "px-4 pb-4 pt-1 flex flex-col gap-3", children: [
        u ? /* @__PURE__ */ e.jsx(
          Br,
          {
            options: i,
            isLoading: d,
            lineId: b,
            planned: f,
            onField: s.setField
          }
        ) : /* @__PURE__ */ e.jsx("div", { className: "flex items-center gap-2", children: /* @__PURE__ */ e.jsx("span", { className: "inline-flex items-center rounded-full bg-accent-subtle px-2.5 py-0.5 text-[11px] font-semibold text-accent", children: t.budgetLineName || "Bütçe kalemi" }) }),
        h != null && /* @__PURE__ */ e.jsxs("span", { className: "text-[11px] text-text-tertiary", children: [
          "kalemde kalan ",
          ye(h, "TRY")
        ] }),
        j && /* @__PURE__ */ e.jsxs(e.Fragment, { children: [
          /* @__PURE__ */ e.jsxs("div", { className: "grid grid-cols-[repeat(auto-fit,minmax(120px,1fr))] gap-3", children: [
            /* @__PURE__ */ e.jsx(wt, { label: "Görev bütçesi", value: ye(f, "TRY") }),
            /* @__PURE__ */ e.jsx(wt, { label: "Gerçekleşen", value: ye(m, "TRY") }),
            /* @__PURE__ */ e.jsx(
              wt,
              {
                label: "Kalan",
                value: ye(y, "TRY"),
                tone: c ? "text-negative" : "text-success"
              }
            )
          ] }),
          /* @__PURE__ */ e.jsxs("div", { children: [
            /* @__PURE__ */ e.jsx("div", { className: "h-2 w-full overflow-hidden rounded-full bg-neutral-subtle", children: /* @__PURE__ */ e.jsx(
              "div",
              {
                className: `h-full rounded-full ${c ? "bg-negative" : N >= 80 ? "bg-warning" : "bg-success"}`,
                style: { width: `${Math.min(Math.max(N, 0), 100)}%` }
              }
            ) }),
            /* @__PURE__ */ e.jsxs("div", { className: "mt-1 text-[11.5px] text-text-tertiary", children: [
              "%",
              N,
              c && /* @__PURE__ */ e.jsx("span", { className: "ml-1 text-negative", children: "· görev bütçesi aşıldı" })
            ] })
          ] })
        ] })
      ] })
    ] })
  );
}
function wt({ label: t, value: s, tone: a }) {
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-1", children: [
    /* @__PURE__ */ e.jsx("span", { className: "text-[10.5px] font-bold uppercase tracking-[.07em] text-text-tertiary", children: t }),
    /* @__PURE__ */ e.jsx(
      "span",
      {
        className: `font-mono text-[15px] font-bold ${a || "text-text-primary"}`,
        style: { fontVariantNumeric: "tabular-nums" },
        children: s
      }
    )
  ] });
}
function Fr({ task: t, taskId: s, form: a, readOnly: r = !1 }) {
  const o = (t == null ? void 0 : t.expenses) || [], i = (t == null ? void 0 : t.incomes) || [], n = (t == null ? void 0 : t.invoices) || [], l = (a ? a.values.projectId : t == null ? void 0 : t.projectId) ?? null, { byExpense: d, enabled: u } = jr(l), b = o.filter((y) => (y.currency || "TRY") === "TRY").reduce((y, N) => y + (N.amount || 0), 0), f = /* @__PURE__ */ e.jsx(Ir, { task: t, form: a, spentByCurrency: b, readOnly: r }), x = /* @__PURE__ */ e.jsx($r, { taskId: s ?? (t == null ? void 0 : t.id) });
  if (o.length === 0 && i.length === 0 && n.length === 0)
    return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-4", children: [
      f,
      /* @__PURE__ */ e.jsxs("div", { className: Te, children: [
        /* @__PURE__ */ e.jsx(Xe, { title: "Görev Finansı", action: x }),
        /* @__PURE__ */ e.jsx(
          be,
          {
            icon: "fa-coins",
            title: "Kayıt yok",
            description: "Bu göreve bağlı gider/gelir kaydı yok (veya finansal verileri görüntüleme yetkiniz bulunmuyor)."
          }
        )
      ] })
    ] });
  const m = Array.from(new Set([...o, ...i].map((y) => y.currency || "TRY"))).map((y) => {
    const N = i.filter((g) => (g.currency || "TRY") === y).reduce((g, T) => g + (T.amount || 0), 0), c = o.filter((g) => (g.currency || "TRY") === y).reduce((g, T) => g + (T.amount || 0), 0);
    return { cur: y, inc: N, exp: c, net: N - c };
  }), j = [
    ...i.map((y) => ({ ...y, kind: "income" })),
    ...o.map((y) => ({ ...y, kind: "expense" }))
  ].sort((y, N) => new Date(N.date || 0) - new Date(y.date || 0));
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-4", children: [
    f,
    m.map(({ cur: y, inc: N, exp: c, net: g }) => /* @__PURE__ */ e.jsxs("div", { className: "grid grid-cols-[repeat(auto-fit,minmax(190px,1fr))] gap-3", children: [
      /* @__PURE__ */ e.jsx(Nt, { label: `Toplam Gelir (${y})`, value: ye(N, y), tone: "text-success", note: "göreve etiketli gelirler" }),
      /* @__PURE__ */ e.jsx(Nt, { label: `Toplam Gider (${y})`, value: ye(c, y), tone: "text-warning", note: "göreve etiketli giderler" }),
      /* @__PURE__ */ e.jsx(
        Nt,
        {
          label: `Net Bakiye (${y})`,
          value: ye(g, y),
          tone: g >= 0 ? "text-success" : "text-negative",
          note: g >= 0 ? "gelir gideri karşılıyor" : "gider gelirden fazla"
        }
      )
    ] }, y)),
    n.length > 0 && /* @__PURE__ */ e.jsx(Pr, { invoices: n, action: j.length === 0 ? x : null }),
    j.length > 0 && /* @__PURE__ */ e.jsxs("div", { className: Te, children: [
      /* @__PURE__ */ e.jsx(Xe, { title: "Finans kalemleri", action: x }),
      j.map((y) => /* @__PURE__ */ e.jsx(
        Er,
        {
          line: y,
          projectId: l,
          matches: y.kind === "expense" ? d.get(y.id) ?? [] : [],
          docsEnabled: u && y.kind === "expense"
        },
        `${y.kind}-${y.id}`
      ))
    ] }),
    /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[11px] text-text-tertiary", children: "Buradan eklenen kayıt göreve ve projesine etiketlenir; düzenleme/silme Finans modülünden yapılır. Evraklar Belgeler modülünde yaşar, buradan gidere bağlanır." })
  ] });
}
function Ar({ taskId: t }) {
  const { attachments: s, isLoading: a, upload: r, remove: o, isUploading: i } = gt(t), n = p.useRef(null), [l, d] = p.useState(!1), u = s.filter((x) => ta(x.fileName)), b = async (x) => {
    var h, m, j, y, N, c;
    if (x) {
      if (!ta(x.name)) {
        (j = (m = (h = window == null ? void 0 : window.abp) == null ? void 0 : h.notify) == null ? void 0 : m.error) == null || j.call(m, "Galeriye yalnız görsel dosya yüklenebilir.");
        return;
      }
      try {
        await r(x), (c = (N = (y = window == null ? void 0 : window.abp) == null ? void 0 : y.notify) == null ? void 0 : N.success) == null || c.call(N, "Görsel yüklendi.");
      } catch (g) {
        F(g, "Görsel yüklenemedi.");
      } finally {
        n.current && (n.current.value = "");
      }
    }
  }, f = async (x, h) => {
    try {
      await o(x);
    } catch (m) {
      F(m, `${h} silinemedi.`);
    }
  };
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-3.5", children: [
    /* @__PURE__ */ e.jsx(
      "input",
      {
        ref: n,
        type: "file",
        accept: "image/*",
        className: "hidden",
        onChange: (x) => {
          var h;
          return b((h = x.target.files) == null ? void 0 : h[0]);
        },
        disabled: i
      }
    ),
    a && u.length === 0 && /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[12.5px] text-text-tertiary", children: "Yükleniyor…" }),
    !a && u.length === 0 && /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[12.5px] text-text-tertiary", children: "Bu görevde henüz görsel yok. Yüklediğiniz görseller Dosyalar sekmesinde de görünür." }),
    u.length > 0 && /* @__PURE__ */ e.jsx("div", { className: "grid grid-cols-[repeat(auto-fill,minmax(180px,1fr))] gap-3", children: u.map((x) => /* @__PURE__ */ e.jsxs(
      "figure",
      {
        className: "group relative m-0 flex flex-col overflow-hidden rounded-[14px] border border-subtle bg-surface-base shadow-xs hover:border-focus hover:shadow-md",
        children: [
          /* @__PURE__ */ e.jsx(
            "a",
            {
              href: x.downloadUrl,
              target: "_blank",
              rel: "noreferrer",
              title: `${x.fileName} — tam boyutta aç`,
              className: "block aspect-[4/3] overflow-hidden bg-neutral-subtle",
              children: /* @__PURE__ */ e.jsx(
                "img",
                {
                  src: x.downloadUrl,
                  alt: x.fileName,
                  loading: "lazy",
                  className: "h-full w-full object-cover transition-transform duration-300 ease-[cubic-bezier(.16,1,.3,1)] group-hover:scale-[1.04]"
                }
              )
            }
          ),
          /* @__PURE__ */ e.jsxs("figcaption", { className: "flex items-center justify-between gap-2 p-2.5", children: [
            /* @__PURE__ */ e.jsxs("div", { className: "min-w-0", children: [
              /* @__PURE__ */ e.jsx("div", { className: "truncate text-[12px] font-bold text-text-primary", title: x.fileName, children: x.fileName }),
              /* @__PURE__ */ e.jsx("div", { className: "font-mono text-[11px] text-text-tertiary", children: qa(x.fileSize) })
            ] }),
            /* @__PURE__ */ e.jsx(
              "button",
              {
                type: "button",
                title: "Sil",
                "aria-label": `${x.fileName} gorselini sil`,
                onClick: () => f(x.id, x.fileName),
                className: "flex shrink-0 items-center justify-center h-[26px] w-[26px] rounded-[7px] text-text-tertiary hover:bg-negative-subtle hover:text-negative cursor-pointer",
                children: /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-trash-can text-[11px]" })
              }
            )
          ] })
        ]
      },
      x.id
    )) }),
    /* @__PURE__ */ e.jsxs(
      "div",
      {
        role: "button",
        tabIndex: 0,
        onClick: () => {
          var x;
          return (x = n.current) == null ? void 0 : x.click();
        },
        onKeyDown: (x) => {
          var h;
          x.key === "Enter" && ((h = n.current) == null || h.click());
        },
        onDragOver: (x) => {
          x.preventDefault(), l || d(!0);
        },
        onDragLeave: () => d(!1),
        onDrop: (x) => {
          var h, m;
          x.preventDefault(), d(!1), b((m = (h = x.dataTransfer) == null ? void 0 : h.files) == null ? void 0 : m[0]);
        },
        className: `flex flex-col items-center justify-center gap-2.5 p-[34px] rounded-2xl border-2 border-dashed cursor-pointer transition-colors duration-fast ${l ? "border-focus bg-primary-subtle" : "border-strong bg-surface-base"}`,
        children: [
          /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${i ? "fa-circle-notch fa-spin" : "fa-images"} text-[26px] ${l ? "text-primary" : "text-text-tertiary"}` }),
          /* @__PURE__ */ e.jsx("span", { className: "text-[13.5px] font-bold text-text-primary", children: i ? "Yükleniyor…" : l ? "Bırakın, yükleyelim" : "Görselleri buraya sürükleyin veya tıklayın" }),
          /* @__PURE__ */ e.jsx("span", { className: "text-[12px] text-text-tertiary", children: "PNG, JPG, GIF, WEBP, SVG · max 25MB" })
        ]
      }
    )
  ] });
}
const zr = [
  { key: "title", label: "Başlık", align: "left" },
  { key: "status", label: "Durum", align: "left" },
  { key: "priority", label: "Öncelik", align: "left" },
  { key: "assignee", label: "Atanan", align: "left" },
  { key: "dueDate", label: "Termin", align: "right" }
];
function ra(t, s) {
  switch (s) {
    case "title":
      return (t.title || "").toLocaleLowerCase("tr");
    case "status":
      return t.status ?? -1;
    case "priority":
      return t.priority ?? -1;
    case "assignee":
      return (t.assigneeName || "").toLocaleLowerCase("tr");
    case "dueDate":
      return t.dueDate ? new Date(t.dueDate).getTime() : null;
    default:
      return null;
  }
}
function Lr(t, s, a, r) {
  const o = ra(t, a), i = ra(s, a), n = o === null || o === "", l = i === null || i === "";
  return n && l ? 0 : n ? 1 : l ? -1 : o === i ? 0 : (o < i ? -1 : 1) * (r === "asc" ? 1 : -1);
}
function Kr({ task: t = {}, onOpenSubtask: s }) {
  const [a, r] = p.useState({ key: "dueDate", dir: "asc" }), o = (t == null ? void 0 : t.subTasks) ?? [], i = p.useMemo(
    () => [...o].sort((l, d) => Lr(l, d, a.key, a.dir)),
    [o, a.key, a.dir]
  ), n = (l) => r((d) => d.key === l ? { key: l, dir: d.dir === "asc" ? "desc" : "asc" } : { key: l, dir: "asc" });
  return o.length === 0 ? /* @__PURE__ */ e.jsx(
    be,
    {
      icon: "fa-table",
      title: "Alt görev yok",
      description: "Alt Görevler sekmesinden ekledikleriniz burada tablo olarak listelenir."
    }
  ) : /* @__PURE__ */ e.jsx("div", { className: `${Te} overflow-x-auto`, children: /* @__PURE__ */ e.jsxs("table", { className: "w-full border-collapse text-[12.5px]", children: [
    /* @__PURE__ */ e.jsx("thead", { children: /* @__PURE__ */ e.jsx("tr", { className: "bg-surface-raised", children: zr.map((l) => {
      const d = a.key === l.key;
      return /* @__PURE__ */ e.jsx(
        "th",
        {
          scope: "col",
          "aria-sort": d ? a.dir === "asc" ? "ascending" : "descending" : "none",
          className: `px-3.5 py-2.5 border-b border-subtle font-bold text-text-secondary whitespace-nowrap ${l.align === "right" ? "text-right" : "text-left"}`,
          children: /* @__PURE__ */ e.jsxs(
            "button",
            {
              type: "button",
              onClick: () => n(l.key),
              className: `inline-flex items-center gap-1.5 bg-transparent border-0 p-0 cursor-pointer font-bold ${d ? "text-text-primary" : "text-text-secondary hover:text-text-primary"}`,
              children: [
                l.label,
                /* @__PURE__ */ e.jsx("i", { className: `fa-solid text-[9px] ${d ? a.dir === "asc" ? "fa-arrow-up-short-wide" : "fa-arrow-down-wide-short" : "fa-sort opacity-40"}` })
              ]
            }
          )
        },
        l.key
      );
    }) }) }),
    /* @__PURE__ */ e.jsx("tbody", { children: i.map((l) => {
      const d = ge(l.status), u = bt(l.priority), b = Pa(l.dueDate, void 0, l.status);
      return /* @__PURE__ */ e.jsxs(
        "tr",
        {
          onClick: () => s == null ? void 0 : s(l.id),
          className: "border-b border-subtle last:border-b-0 cursor-pointer hover:bg-surface-raised",
          children: [
            /* @__PURE__ */ e.jsxs("td", { className: "px-3.5 py-2.5 max-w-[320px]", children: [
              /* @__PURE__ */ e.jsx(
                "button",
                {
                  type: "button",
                  onClick: (f) => {
                    f.stopPropagation(), s == null || s(l.id);
                  },
                  title: l.title,
                  className: `block w-full truncate bg-transparent border-0 p-0 text-left font-semibold cursor-pointer ${l.status === 4 ? "line-through text-text-tertiary" : "text-text-primary"}`,
                  children: l.title
                }
              ),
              l.code && /* @__PURE__ */ e.jsx("div", { className: "font-mono text-[11px] text-text-tertiary", children: l.code })
            ] }),
            /* @__PURE__ */ e.jsx("td", { className: "px-3.5 py-2.5", children: /* @__PURE__ */ e.jsx("span", { className: "flex", children: /* @__PURE__ */ e.jsxs(De, { bg: d.bg, fg: d.fg, children: [
              /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${d.icon} text-[9px] mr-1` }),
              d.label
            ] }) }) }),
            /* @__PURE__ */ e.jsx("td", { className: "px-3.5 py-2.5", children: /* @__PURE__ */ e.jsx("span", { className: "flex", children: /* @__PURE__ */ e.jsxs(De, { bg: u.bg, fg: u.fg, children: [
              /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${u.icon} text-[9px] mr-1` }),
              u.label
            ] }) }) }),
            /* @__PURE__ */ e.jsx("td", { className: "px-3.5 py-2.5", children: l.assigneeName ? /* @__PURE__ */ e.jsxs("span", { className: "flex items-center gap-2 min-w-0", children: [
              /* @__PURE__ */ e.jsx(yt, { name: l.assigneeName, size: 22 }),
              /* @__PURE__ */ e.jsx("span", { className: "truncate text-text-secondary", children: l.assigneeName })
            ] }) : /* @__PURE__ */ e.jsx("span", { className: "text-text-tertiary", children: "Atanmadı" }) }),
            /* @__PURE__ */ e.jsxs("td", { className: `px-3.5 py-2.5 text-right whitespace-nowrap ${b.tone}`, children: [
              l.dueDate ? Ge(l.dueDate) : "—",
              b.hint && /* @__PURE__ */ e.jsx("div", { className: "text-[11px]", children: b.hint })
            ] })
          ]
        },
        l.id
      );
    }) })
  ] }) });
}
function Mr({ taskId: t, task: s = {}, onOpenSubtask: a }) {
  const r = ie(), o = (s == null ? void 0 : s.subTasks) ?? [], [i, n] = p.useState(null), [l, d] = p.useState(null), u = async (b, f) => {
    const x = o.find((h) => h.id === b);
    if (!(!x || x.status === f || !Ze(x).canChangeStatus)) {
      d(b);
      try {
        await Promise.resolve(window.apya.platform.tasks.task.updateStatus(b, f)), await r.invalidateQueries({ queryKey: ["task-detail", t] });
      } catch (h) {
        F(h, "Alt görev durumu güncellenemedi.");
      } finally {
        d(null);
      }
    }
  };
  return o.length === 0 ? /* @__PURE__ */ e.jsx(
    be,
    {
      icon: "fa-table-columns",
      title: "Alt görev yok",
      description: "Alt Görevler sekmesinden ekledikleriniz burada duruma göre sütunlanır."
    }
  ) : (
    // 🔴 `grid-cols-[repeat(4,minmax(190px,1fr))]` KULLANMA: Tailwind bu keyfi
    // değer için kural ÜRETMİYOR (repeat(auto-fit,…) üretiliyor, repeat(4,…)
    // üretilmiyor) → sınıf HTML'de durur ama CSS'i yoktur ve ızgara sessizce
    // tek sütuna düşer. auto-fit zaten istediğimizi yapıyor: dört durum
    // sütunu geniş alanda yan yana, dar alanda alt alta sarar.
    /* @__PURE__ */ e.jsx("div", { className: "grid grid-cols-[repeat(auto-fit,minmax(190px,1fr))] gap-3 items-start", children: Ht.map((b) => {
      const f = ge(b), x = o.filter((m) => m.status === b), h = i === b;
      return /* @__PURE__ */ e.jsxs(
        "section",
        {
          "aria-label": `${f.label} sütunu`,
          onDragOver: (m) => {
            m.preventDefault(), i !== b && n(b);
          },
          onDragLeave: () => n((m) => m === b ? null : m),
          onDrop: (m) => {
            var y;
            m.preventDefault(), n(null);
            const j = (y = m.dataTransfer) == null ? void 0 : y.getData("text/plain");
            j && u(j, b);
          },
          className: `flex flex-col gap-2 p-2.5 rounded-2xl border bg-surface-raised min-h-[120px] transition-colors duration-fast ${h ? "border-focus bg-primary-subtle" : "border-subtle"}`,
          children: [
            /* @__PURE__ */ e.jsxs("header", { className: "flex items-center gap-2 px-1", children: [
              /* @__PURE__ */ e.jsx("span", { className: `h-2 w-2 rounded-full ${f.dot}` }),
              /* @__PURE__ */ e.jsx("h3", { className: "m-0 flex-1 text-[12px] font-bold text-text-primary", children: f.label }),
              /* @__PURE__ */ e.jsx("span", { className: "font-mono text-[11px] font-bold text-text-tertiary", children: x.length })
            ] }),
            x.map((m) => {
              const j = bt(m.priority), y = Ze(m).canChangeStatus;
              return /* @__PURE__ */ e.jsxs(
                "article",
                {
                  draggable: y,
                  onDragStart: (N) => {
                    var c;
                    return (c = N.dataTransfer) == null ? void 0 : c.setData("text/plain", m.id);
                  },
                  role: "button",
                  tabIndex: 0,
                  onClick: () => a == null ? void 0 : a(m.id),
                  onKeyDown: (N) => {
                    N.key === "Enter" && (a == null || a(m.id));
                  },
                  className: `flex flex-col gap-2 p-2.5 rounded-[12px] border border-subtle bg-surface-base shadow-xs cursor-pointer hover:border-focus hover:shadow-md ${l === m.id ? "opacity-60" : ""}`,
                  children: [
                    /* @__PURE__ */ e.jsx("span", { className: "text-[12.5px] font-semibold text-text-primary line-clamp-2", children: m.title }),
                    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-2", children: [
                      /* @__PURE__ */ e.jsxs("span", { className: `text-[10.5px] font-bold ${j.fg}`, children: [
                        /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${j.icon} text-[9px] mr-1` }),
                        j.label
                      ] }),
                      m.dueDate && /* @__PURE__ */ e.jsx("span", { className: "font-mono text-[10.5px] text-text-tertiary", children: Ge(m.dueDate) })
                    ] }),
                    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-2 pt-2 border-t border-subtle", children: [
                      m.assigneeName ? /* @__PURE__ */ e.jsx(yt, { name: m.assigneeName, size: 20 }) : /* @__PURE__ */ e.jsx("span", { className: "text-[10.5px] text-text-tertiary", children: "Atanmadı" }),
                      /* @__PURE__ */ e.jsx(
                        "select",
                        {
                          "aria-label": `${m.title} durumunu değiştir`,
                          value: m.status,
                          onClick: (N) => N.stopPropagation(),
                          onChange: (N) => u(m.id, Number(N.target.value)),
                          disabled: !y,
                          className: `h-[24px] px-1.5 rounded-[6px] border border-subtle bg-surface-base text-[10.5px] text-text-secondary ${y ? "cursor-pointer" : "cursor-default"}`,
                          children: Ht.map((N) => /* @__PURE__ */ e.jsx("option", { value: N, children: ge(N).label }, N))
                        }
                      )
                    ] })
                  ]
                },
                m.id
              );
            })
          ]
        },
        b
      );
    }) })
  );
}
const Rr = [
  "Ocak",
  "Şubat",
  "Mart",
  "Nisan",
  "Mayıs",
  "Haziran",
  "Temmuz",
  "Ağustos",
  "Eylül",
  "Ekim",
  "Kasım",
  "Aralık"
], qr = ["Pzt", "Sal", "Çar", "Per", "Cum", "Cmt", "Paz"], na = (t) => String(t).padStart(2, "0"), Ua = (t, s, a) => `${t}-${na(s + 1)}-${na(a)}`;
function Ft(t) {
  if (!t) return null;
  const s = /^(\d{4}-\d{2}-\d{2})/.exec(String(t));
  return s ? s[1] : null;
}
function Gr(t, s) {
  const r = (new Date(t, s, 1).getDay() + 6) % 7, o = new Date(t, s + 1, 0).getDate(), i = [];
  for (let n = 0; n < 42; n++) {
    const l = n - r + 1;
    i.push(l >= 1 && l <= o ? { key: Ua(t, s, l), day: l, inMonth: !0 } : { key: `bos-${n}`, day: null, inMonth: !1 });
  }
  return i;
}
function Yr(t) {
  const s = /* @__PURE__ */ new Map(), a = (r, o) => {
    const i = Ft(r);
    i && (s.has(i) || s.set(i, []), s.get(i).push(o));
  };
  a(t == null ? void 0 : t.startDate, { id: t == null ? void 0 : t.id, title: t == null ? void 0 : t.title, kind: "start", isSelf: !0, status: t == null ? void 0 : t.status }), a(t == null ? void 0 : t.dueDate, { id: t == null ? void 0 : t.id, title: t == null ? void 0 : t.title, kind: "due", isSelf: !0, status: t == null ? void 0 : t.status });
  for (const r of (t == null ? void 0 : t.subTasks) ?? [])
    a(r.startDate, { id: r.id, title: r.title, kind: "start", isSelf: !1, status: r.status }), a(r.dueDate, { id: r.id, title: r.title, kind: "due", isSelf: !1, status: r.status });
  return s;
}
function _r({ task: t = {}, onOpenSubtask: s }) {
  const a = p.useMemo(() => Yr(t), [t]), [r, o] = p.useState(() => {
    const u = Ft(t == null ? void 0 : t.startDate) ?? Ft(t == null ? void 0 : t.dueDate);
    if (u) {
      const [f, x] = u.split("-").map(Number);
      return { year: f, month: x - 1 };
    }
    const b = /* @__PURE__ */ new Date();
    return { year: b.getFullYear(), month: b.getMonth() };
  }), i = p.useMemo(() => Gr(r.year, r.month), [r.year, r.month]), n = (u) => o(({ year: b, month: f }) => {
    const x = f + u;
    return { year: b + Math.floor(x / 12), month: (x % 12 + 12) % 12 };
  }), l = /* @__PURE__ */ new Date(), d = Ua(l.getFullYear(), l.getMonth(), l.getDate());
  return a.size === 0 ? /* @__PURE__ */ e.jsx(
    be,
    {
      icon: "fa-calendar",
      title: "Takvimde gösterilecek tarih yok",
      description: "Göreve başlangıç veya termin tarihi girildiğinde burada aylık takvimde görünür."
    }
  ) : /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col rounded-2xl border border-subtle bg-surface-base shadow-xs overflow-hidden", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-3 px-3.5 py-3 border-b border-subtle bg-surface-raised", children: [
      /* @__PURE__ */ e.jsxs("h2", { className: "m-0 text-[13.5px] font-bold text-text-primary", children: [
        Rr[r.month],
        " ",
        r.year
      ] }),
      /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-1.5", children: [
        /* @__PURE__ */ e.jsx(
          "button",
          {
            type: "button",
            "aria-label": "Önceki ay",
            onClick: () => n(-1),
            className: "flex items-center justify-center h-7 w-7 rounded-lg text-text-tertiary hover:bg-surface-hover hover:text-text-primary cursor-pointer",
            children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-chevron-left text-[11px]" })
          }
        ),
        /* @__PURE__ */ e.jsx(
          "button",
          {
            type: "button",
            onClick: () => o({ year: l.getFullYear(), month: l.getMonth() }),
            className: "h-7 px-2.5 rounded-lg border border-subtle bg-surface-base text-[11.5px] font-semibold text-text-secondary hover:text-text-primary cursor-pointer",
            children: "Bugün"
          }
        ),
        /* @__PURE__ */ e.jsx(
          "button",
          {
            type: "button",
            "aria-label": "Sonraki ay",
            onClick: () => n(1),
            className: "flex items-center justify-center h-7 w-7 rounded-lg text-text-tertiary hover:bg-surface-hover hover:text-text-primary cursor-pointer",
            children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-chevron-right text-[11px]" })
          }
        )
      ] })
    ] }),
    /* @__PURE__ */ e.jsx("div", { className: "grid grid-cols-7 border-b border-subtle bg-surface-raised", children: qr.map((u) => /* @__PURE__ */ e.jsx("span", { className: "px-2 py-1.5 text-center text-[11px] font-bold text-text-tertiary", children: u }, u)) }),
    /* @__PURE__ */ e.jsx("div", { className: "grid grid-cols-7", children: i.map((u) => {
      const b = u.inMonth ? a.get(u.key) ?? [] : [], f = u.key === d;
      return /* @__PURE__ */ e.jsxs(
        "div",
        {
          className: `flex flex-col gap-1 min-h-[76px] p-1.5 border-r border-b border-subtle last-of-type:border-r-0 ${u.inMonth ? "" : "bg-surface-sunken"}`,
          children: [
            u.inMonth && /* @__PURE__ */ e.jsx("span", { className: `self-end font-mono text-[11px] font-bold ${f ? "flex items-center justify-center h-[18px] w-[18px] rounded-full bg-primary text-white" : "text-text-tertiary"}`, children: u.day }),
            b.map((x, h) => {
              const m = ge(x.status);
              return /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  title: `${x.title} — ${x.kind === "due" ? "termin" : "başlangıç"}`,
                  onClick: () => {
                    x.isSelf || s == null || s(x.id);
                  },
                  className: `flex items-center gap-1 w-full px-1.5 py-[3px] rounded-[6px] text-left text-[10.5px] font-semibold ${m.bg} ${m.fg} ${x.isSelf ? "cursor-default" : "cursor-pointer hover:brightness-95"}`,
                  children: [
                    /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${x.kind === "due" ? "fa-flag-checkered" : "fa-play"} text-[8px] shrink-0` }),
                    /* @__PURE__ */ e.jsx("span", { className: "truncate", children: x.title })
                  ]
                },
                `${x.id}-${x.kind}-${h}`
              );
            })
          ]
        },
        u.key
      );
    }) })
  ] });
}
function Je() {
  var s, a, r;
  const t = (r = (a = (s = window == null ? void 0 : window.apya) == null ? void 0 : s.platform) == null ? void 0 : a.tasks) == null ? void 0 : r.task;
  return t || null;
}
function Ur(t) {
  const s = Je();
  return s ? Promise.resolve(s.getDocuments(t)) : Promise.reject(new Error("ABP görev servisi yüklenmedi."));
}
function Vr(t) {
  const s = ie(), a = ["task-documents", t], r = H({
    queryKey: a,
    queryFn: () => Ur(t),
    enabled: !!t,
    staleTime: 3e4,
    meta: { persist: !1 },
    retry: !1
  }), o = () => s.invalidateQueries({ queryKey: a }), i = ae({
    mutationFn: (d) => Promise.resolve(Je().createDocument(t, d)),
    onSuccess: o
  }), n = ae({
    mutationFn: ({ id: d, title: u, content: b }) => Promise.resolve(Je().updateDocument(d, { title: u, content: b })),
    onSuccess: (d) => {
      o(), d != null && d.id && s.setQueryData(["task-document", d.id], d);
    }
  }), l = ae({
    mutationFn: (d) => Promise.resolve(Je().deleteDocument(d)),
    onSuccess: o
  });
  return {
    documents: r.data ?? [],
    isLoading: r.isLoading,
    createDocument: i.mutateAsync,
    updateDocument: n.mutateAsync,
    removeDocument: l.mutateAsync,
    isSaving: n.isPending
  };
}
function Or(t) {
  return H({
    queryKey: ["task-document", t],
    queryFn: () => Promise.resolve(Je().getDocument(t)),
    enabled: !!t,
    /* Kayıt tam değiştirir (updateDocument {id,title,content}); bayat gövdeden
       kaydetmek başka ekranda yapılan değişikliği ezer. */
    meta: { persist: !1 },
    retry: !1
  });
}
function Qr({ taskId: t, readOnly: s = !1 }) {
  const { documents: a, isLoading: r, createDocument: o, updateDocument: i, removeDocument: n, isSaving: l } = Vr(t), [d, u] = p.useState(null), [b, f] = p.useState(""), [x, h] = p.useState(""), [m, j] = p.useState(!1), [y, N] = p.useState(!1), { data: c, isFetching: g } = Or(d);
  p.useEffect(() => {
    !c || c.id !== d || (f(c.title ?? ""), h(c.content ?? ""), j(!1));
  }, [c == null ? void 0 : c.id]);
  const T = async () => {
    try {
      const I = await o("Yeni belge");
      I != null && I.id && u(I.id);
    } catch (I) {
      F(I, "Belge oluşturulamadı.");
    }
  }, $ = async () => {
    var O, R, z, q, U, _;
    const I = b.trim();
    if (!I)
      return (z = (R = (O = window == null ? void 0 : window.abp) == null ? void 0 : O.notify) == null ? void 0 : R.error) == null || z.call(R, "Belge başlığı boş olamaz."), !1;
    try {
      return await i({ id: d, title: I, content: x }), j(!1), (_ = (U = (q = window == null ? void 0 : window.abp) == null ? void 0 : q.notify) == null ? void 0 : U.success) == null || _.call(U, "Belge kaydedildi."), !0;
    } catch (G) {
      return F(G, "Belge kaydedilemedi."), !1;
    }
  }, M = async (I, O) => {
    try {
      await n(I), d === I && u(null);
    } catch (R) {
      F(R, `“${O}” silinemedi.`);
    }
  }, se = () => {
    if (m) {
      N(!0);
      return;
    }
    u(null);
  };
  return d ? /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-3.5", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5", children: [
      /* @__PURE__ */ e.jsx(
        "button",
        {
          type: "button",
          onClick: se,
          "aria-label": "Belge listesine dön",
          className: "flex items-center justify-center h-8 w-8 rounded-[9px] border border-subtle bg-surface-base text-text-tertiary hover:text-text-primary cursor-pointer",
          children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-arrow-left text-[12px]" })
        }
      ),
      /* @__PURE__ */ e.jsx(
        "input",
        {
          type: "text",
          value: b,
          readOnly: s,
          "aria-label": "Belge başlığı",
          onChange: (I) => {
            f(I.target.value), j(!0);
          },
          className: "flex-1 min-w-0 h-9 px-3 rounded-[10px] border border-subtle bg-surface-base text-[13.5px] font-bold text-text-primary focus:border-focus focus:shadow-focus focus:outline-none"
        }
      ),
      !s && /* @__PURE__ */ e.jsxs(
        "button",
        {
          type: "button",
          onClick: $,
          disabled: l || !m,
          className: `flex items-center gap-2 h-9 px-3.5 rounded-[10px] text-white text-[12.5px] font-bold ${l || !m ? "bg-border-strong cursor-not-allowed" : "bg-primary hover:bg-primary-hover cursor-pointer"}`,
          children: [
            /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${l ? "fa-circle-notch fa-spin" : "fa-floppy-disk"} text-[11px]` }),
            l ? "Kaydediliyor…" : m ? "Kaydet" : "Kaydedildi"
          ]
        }
      )
    ] }),
    g && !c ? /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[12.5px] text-text-tertiary", children: "Belge yükleniyor…" }) : /* @__PURE__ */ e.jsx(
      Ea,
      {
        value: x,
        ariaLabel: "Belge içeriği",
        placeholder: "Belgeyi buraya yazın…",
        readOnly: s,
        onChange: (I) => {
          h(I), j(!0);
        }
      }
    ),
    /* @__PURE__ */ e.jsx(
      Kt,
      {
        open: y,
        isSaving: l,
        onStay: () => N(!1),
        onDiscard: () => {
          N(!1), j(!1), u(null);
        },
        onSave: async () => {
          const I = await $();
          N(!1), I && u(null);
        }
      }
    )
  ] }) : /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-3.5", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-3", children: [
      /* @__PURE__ */ e.jsx("h2", { className: "m-0 text-[14px] font-bold text-text-primary", children: "Belgeler" }),
      !s && /* @__PURE__ */ e.jsxs(
        "button",
        {
          type: "button",
          onClick: T,
          className: "flex items-center gap-2 h-[34px] px-3.5 rounded-[10px] bg-primary text-white text-[12.5px] font-bold cursor-pointer hover:bg-primary-hover",
          children: [
            /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-plus text-[11px]" }),
            "Yeni belge"
          ]
        }
      )
    ] }),
    r && a.length === 0 && /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[12.5px] text-text-tertiary", children: "Yükleniyor…" }),
    !r && a.length === 0 && /* @__PURE__ */ e.jsx(
      be,
      {
        icon: "fa-file-lines",
        title: "Henüz belge yok",
        description: "Toplantı notu, teknik şartname ya da teslim tutanağı gibi metinleri buraya yazabilirsiniz."
      }
    ),
    a.length > 0 && /* @__PURE__ */ e.jsx("div", { className: "flex flex-col rounded-2xl border border-subtle bg-surface-base shadow-xs overflow-hidden", children: a.map((I) => /* @__PURE__ */ e.jsxs(
      "div",
      {
        className: "group flex items-center gap-3 px-3.5 py-3 border-b border-subtle last:border-b-0 hover:bg-surface-raised",
        children: [
          /* @__PURE__ */ e.jsx("span", { className: "flex shrink-0 items-center justify-center h-9 w-9 rounded-[10px] bg-primary-subtle text-primary", children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-file-lines text-[14px]" }) }),
          /* @__PURE__ */ e.jsxs(
            "button",
            {
              type: "button",
              onClick: () => u(I.id),
              className: "flex-1 min-w-0 bg-transparent border-0 p-0 text-left cursor-pointer",
              children: [
                /* @__PURE__ */ e.jsx("span", { className: "block truncate text-[13px] font-bold text-text-primary", children: I.title }),
                /* @__PURE__ */ e.jsx("span", { className: "block text-[11.5px] text-text-tertiary", children: I.contentLength > 0 ? `${I.editorName} · ${mt(I.lastModificationTime ?? I.creationTime)}` : "Boş belge — açıp yazmaya başlayın" })
              ]
            }
          ),
          !s && /* @__PURE__ */ e.jsx(
            "button",
            {
              type: "button",
              title: "Sil",
              "aria-label": `${I.title} belgesini sil`,
              onClick: () => M(I.id, I.title),
              className: "flex shrink-0 items-center justify-center h-[28px] w-[28px] rounded-[8px] text-text-tertiary opacity-0 group-hover:opacity-100 hover:bg-negative-subtle hover:text-negative cursor-pointer",
              children: /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-trash-can text-[12px]" })
            }
          )
        ]
      },
      I.id
    )) })
  ] });
}
function qe() {
  var s, a, r;
  const t = (r = (a = (s = window == null ? void 0 : window.apya) == null ? void 0 : s.platform) == null ? void 0 : a.tasks) == null ? void 0 : r.task;
  return t || null;
}
function Hr(t) {
  const s = qe();
  return s ? Promise.resolve(s.getLinkedForms(t)) : Promise.reject(new Error("ABP görev servisi yüklenmedi."));
}
function Wr(t) {
  const s = ie(), a = ["task-forms", t], r = H({
    queryKey: a,
    queryFn: () => Hr(t),
    enabled: !!t,
    staleTime: 3e4,
    meta: { persist: !1 },
    retry: !1
  }), o = () => s.invalidateQueries({ queryKey: a }), i = ae({
    mutationFn: (d) => Promise.resolve(qe().linkForm(t, d)),
    onSuccess: o
  }), n = ae({
    mutationFn: (d) => Promise.resolve(qe().unlinkForm(d)),
    onSuccess: o
  }), l = ae({
    mutationFn: ({ linkId: d, value: u }) => Promise.resolve(qe().setFormGuestFillable(d, u)),
    onSuccess: o
  });
  return {
    forms: r.data ?? [],
    isLoading: r.isLoading,
    linkForm: i.mutateAsync,
    unlinkForm: n.mutateAsync,
    setGuestFillable: l.mutateAsync,
    isLinking: i.isPending
  };
}
function Jr(t, s) {
  return H({
    queryKey: ["task-form-options", t],
    queryFn: () => Promise.resolve(qe().getFormOptions(t)),
    enabled: !!t && !!s,
    meta: { persist: !1 },
    retry: !1
  });
}
function Zr(t, s) {
  return H({
    queryKey: ["task-form-responses", t, s],
    queryFn: () => Promise.resolve(qe().getFormResponses(t, s)),
    enabled: !!t && !!s,
    meta: { persist: !1 },
    retry: !1
  });
}
function Xr({ taskId: t, documentId: s }) {
  const { data: a, isLoading: r } = Zr(t, s);
  return r ? /* @__PURE__ */ e.jsx("p", { className: "m-0 px-3.5 py-2.5 text-[12px] text-text-tertiary", children: "Yanıtlar yükleniyor…" }) : a != null && a.length ? /* @__PURE__ */ e.jsx("ul", { className: "m-0 list-none p-0", children: a.map((o) => /* @__PURE__ */ e.jsxs("li", { className: "flex items-center justify-between gap-3 px-3.5 py-2 border-t border-subtle", children: [
    /* @__PURE__ */ e.jsxs("span", { className: "flex items-center gap-2 min-w-0", children: [
      /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${o.isGuestSubmission ? "fa-user-clock" : "fa-user"} text-[10px] text-text-tertiary` }),
      /* @__PURE__ */ e.jsx("span", { className: "truncate text-[12.5px] text-text-primary", children: o.respondentName }),
      o.isGuestSubmission && /* @__PURE__ */ e.jsx("span", { className: "shrink-0 text-[10.5px] text-text-tertiary", children: "· dış" })
    ] }),
    /* @__PURE__ */ e.jsx("span", { className: "shrink-0 font-mono text-[11px] text-text-tertiary", children: mt(o.creationTime) })
  ] }, o.id)) }) : /* @__PURE__ */ e.jsx("p", { className: "m-0 px-3.5 py-2.5 text-[12px] text-text-tertiary", children: "Bu görevde henüz yanıt yok." });
}
function en({ taskId: t, readOnly: s = !1 }) {
  const { forms: a, isLoading: r, linkForm: o, unlinkForm: i, setGuestFillable: n, isLinking: l } = Wr(t), [d, u] = p.useState(!1), [b, f] = p.useState(null), { data: x, isLoading: h } = Jr(t, d), m = ne("Platform.Tasks.ShareExternally"), j = async (c) => {
    try {
      await o(c), u(!1);
    } catch (g) {
      F(g, "Form bağlanamadı.");
    }
  }, y = async (c) => {
    if (window.confirm(`“${c.title}” bağlantısı kaldırılsın mı? Form ve toplanmış yanıtlar silinmez.`))
      try {
        await i(c.id);
      } catch (g) {
        F(g, "Bağlantı kaldırılamadı.");
      }
  }, N = async (c, g) => {
    try {
      await n({ linkId: c.id, value: g });
    } catch (T) {
      F(T, "Ayar değiştirilemedi.");
    }
  };
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-3.5", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-3", children: [
      /* @__PURE__ */ e.jsx("h2", { className: "m-0 text-[14px] font-bold text-text-primary", children: "Formlar" }),
      !s && /* @__PURE__ */ e.jsxs(
        "button",
        {
          type: "button",
          onClick: () => u((c) => !c),
          className: "flex items-center gap-2 h-[34px] px-3.5 rounded-[10px] bg-primary text-white text-[12.5px] font-bold cursor-pointer hover:bg-primary-hover",
          children: [
            /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${d ? "fa-xmark" : "fa-plus"} text-[11px]` }),
            d ? "Kapat" : "Form bağla"
          ]
        }
      )
    ] }),
    d && /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col rounded-2xl border border-subtle bg-surface-raised overflow-hidden", children: [
      h && /* @__PURE__ */ e.jsx("p", { className: "m-0 px-3.5 py-3 text-[12.5px] text-text-tertiary", children: "Formlar yükleniyor…" }),
      !h && !(x != null && x.length) && /* @__PURE__ */ e.jsx("p", { className: "m-0 px-3.5 py-3 text-[12.5px] text-text-tertiary", children: "Bağlanabilecek form yok. Önce Form Yönetimi'nden bir form oluşturun." }),
      x == null ? void 0 : x.map((c) => /* @__PURE__ */ e.jsxs(
        "button",
        {
          type: "button",
          disabled: c.isLinked || l,
          onClick: () => j(c.documentId),
          className: `flex items-center justify-between gap-3 px-3.5 py-2.5 border-b border-subtle last:border-b-0 text-left ${c.isLinked ? "cursor-not-allowed opacity-55" : "cursor-pointer hover:bg-surface-hover"}`,
          children: [
            /* @__PURE__ */ e.jsx("span", { className: "truncate text-[12.5px] font-semibold text-text-primary", children: c.title }),
            /* @__PURE__ */ e.jsx("span", { className: "shrink-0 text-[11px] text-text-tertiary", children: c.isLinked ? "zaten bağlı" : c.isPublished ? "yayında" : "taslak" })
          ]
        },
        c.documentId
      ))
    ] }),
    r && a.length === 0 && /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[12.5px] text-text-tertiary", children: "Yükleniyor…" }),
    !r && a.length === 0 && !d && /* @__PURE__ */ e.jsx(
      be,
      {
        icon: "fa-clipboard-list",
        title: "Göreve bağlı form yok",
        description: "Saha formu, kabul kontrol listesi ya da anket bağlayıp yanıtları bu görevin altında toplayabilirsiniz."
      }
    ),
    a.map((c) => /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col rounded-2xl border border-subtle bg-surface-base shadow-xs overflow-hidden", children: [
      /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-3 px-3.5 py-3", children: [
        /* @__PURE__ */ e.jsx("span", { className: "flex shrink-0 items-center justify-center h-9 w-9 rounded-[10px] bg-primary-subtle text-primary", children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-clipboard-list text-[14px]" }) }),
        /* @__PURE__ */ e.jsxs(
          "button",
          {
            type: "button",
            onClick: () => f((g) => g === c.documentId ? null : c.documentId),
            className: "flex-1 min-w-0 bg-transparent border-0 p-0 text-left cursor-pointer",
            children: [
              /* @__PURE__ */ e.jsxs("span", { className: "flex items-center gap-2", children: [
                /* @__PURE__ */ e.jsx("span", { className: "truncate text-[13px] font-bold text-text-primary", children: c.title }),
                !c.isPublished && /* @__PURE__ */ e.jsx("span", { className: "shrink-0 text-[10.5px] font-bold text-warning", children: "taslak" })
              ] }),
              /* @__PURE__ */ e.jsx("span", { className: "block text-[11.5px] text-text-tertiary", children: c.responseCount > 0 ? `${c.responseCount} yanıt · bu görevde` : "Bu görevde henüz yanıt yok" })
            ]
          }
        ),
        c.responseCount > 0 && /* @__PURE__ */ e.jsx(Ra, { children: c.responseCount }),
        c.isPublished && c.slug && /* @__PURE__ */ e.jsx(
          "a",
          {
            href: `/f/${c.slug}?taskId=${c.taskId}`,
            target: "_blank",
            rel: "noreferrer",
            title: "Formu doldur",
            "aria-label": `${c.title} formunu doldur`,
            className: "flex shrink-0 items-center justify-center h-[28px] w-[28px] rounded-[8px] text-text-tertiary hover:bg-primary-subtle hover:text-primary",
            children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-arrow-up-right-from-square text-[11px]" })
          }
        ),
        !s && /* @__PURE__ */ e.jsx(
          "button",
          {
            type: "button",
            title: "Bağlantıyı kaldır",
            "aria-label": `${c.title} bağlantısını kaldır`,
            onClick: () => y(c),
            className: "flex shrink-0 items-center justify-center h-[28px] w-[28px] rounded-[8px] text-text-tertiary hover:bg-negative-subtle hover:text-negative cursor-pointer",
            children: /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-trash-can text-[12px]" })
          }
        )
      ] }),
      m && !s && c.isPublished && /* @__PURE__ */ e.jsxs("label", { className: "flex items-center gap-2 px-3.5 pb-3 text-[11.5px] text-text-secondary cursor-pointer", children: [
        /* @__PURE__ */ e.jsx(
          "input",
          {
            type: "checkbox",
            checked: !!c.isGuestFillable,
            onChange: (g) => N(c, g.target.checked)
          }
        ),
        "Süreli paylaşım linkiyle ekip dışından da doldurulabilsin"
      ] }),
      b === c.documentId && /* @__PURE__ */ e.jsx(Xr, { taskId: t, documentId: c.documentId })
    ] }, c.id))
  ] });
}
const tn = {
  0: "bg-neutral-400",
  1: "bg-text-tertiary",
  2: "bg-warning",
  3: "bg-primary",
  4: "bg-success"
};
function kt(t) {
  if (!t) return null;
  const s = new Date(t);
  return Number.isNaN(s.getTime()) ? null : s;
}
const Oe = (t) => t ? new Intl.DateTimeFormat("tr-TR", { day: "2-digit", month: "2-digit" }).format(t) : "—";
function an({ task: t = {} }) {
  const s = p.useMemo(() => [{ ...t, __main: !0 }, ...t.subTasks || []].map((n, l) => ({
    id: n.id || `row-${l}`,
    name: n.title || "Başlıksız görev",
    isMain: !!n.__main,
    start: kt(n.startDate),
    end: kt(n.dueDate) || kt(n.completedDate),
    status: n.status ?? 1
  })), [t]), { min: a, span: r } = p.useMemo(() => {
    const i = s.flatMap((d) => [d.start, d.end]).filter(Boolean).map((d) => d.getTime());
    if (i.length === 0) return { min: null, span: 0 };
    const n = Math.min(...i), l = Math.max(...i);
    return { min: n, span: Math.max(1, l - n) };
  }, [s]), o = p.useMemo(() => a === null ? [] : [0, 1, 2, 3].map((i) => new Date(a + r * i / 4)), [a, r]);
  return a === null ? /* @__PURE__ */ e.jsx("div", { className: Te, children: /* @__PURE__ */ e.jsx(
    be,
    {
      icon: "fa-bars-staggered",
      title: "Zaman çizelgesi çizilemiyor",
      description: "Görevde veya alt görevlerde başlangıç–bitiş tarihi tanımlı olmalı."
    }
  ) }) : /* @__PURE__ */ e.jsxs("div", { className: "rounded-2xl border border-subtle bg-surface-base p-[18px] shadow-xs overflow-hidden", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between mb-4", children: [
      /* @__PURE__ */ e.jsx("h2", { className: "m-0 text-[14px] font-bold text-text-primary", children: "Zaman çizelgesi" }),
      /* @__PURE__ */ e.jsxs("span", { className: "text-[11.5px] text-text-tertiary", children: [
        Oe(new Date(a)),
        " – ",
        Oe(new Date(a + r))
      ] })
    ] }),
    /* @__PURE__ */ e.jsx("div", { className: "grid grid-cols-4 gap-0 pl-[170px] mb-2 lt-860:pl-[110px]", children: o.map((i, n) => /* @__PURE__ */ e.jsx(
      "span",
      {
        className: "pl-2 border-l border-subtle text-[10.5px] font-bold uppercase tracking-[.06em] text-text-tertiary",
        children: Oe(i)
      },
      n
    )) }),
    /* @__PURE__ */ e.jsx("div", { className: "flex flex-col gap-1.5", children: s.map((i) => {
      const n = i.start ? i.start.getTime() : a, l = i.end ? Math.max(i.end.getTime(), n) : n, d = (n - a) / r * 100, u = Math.max(2, (l - n) / r * 100), b = Math.max(1, Math.round((l - n) / 864e5));
      return /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-0 h-9", children: [
        /* @__PURE__ */ e.jsx(
          "span",
          {
            className: `w-[170px] lt-860:w-[110px] shrink-0 pr-3 truncate text-[12.5px] ${i.isMain ? "font-bold text-text-primary" : "font-semibold text-text-secondary"}`,
            title: i.name,
            children: i.name
          }
        ),
        /* @__PURE__ */ e.jsx("div", { className: "relative flex-1 h-full rounded-lg bg-neutral-subtle", children: /* @__PURE__ */ e.jsx(
          "div",
          {
            className: `absolute top-[7px] bottom-[7px] flex items-center px-2.5 rounded-[7px] shadow-xs ${tn[i.status] || "bg-primary"}`,
            style: { left: `${d}%`, width: `${u}%` },
            title: `${Oe(i.start)} – ${Oe(i.end)}`,
            children: /* @__PURE__ */ e.jsxs("span", { className: "truncate text-[10.5px] font-bold text-white", children: [
              b,
              "g"
            ] })
          }
        ) })
      ] }, i.id);
    }) })
  ] });
}
function At(t, s = {}) {
  return {
    title: t.title,
    description: t.description ?? null,
    startDate: (t.startDate ?? "").slice(0, 10),
    dueDate: t.dueDate ? t.dueDate.slice(0, 10) : null,
    status: t.status,
    priority: t.priority,
    assigneeId: t.assigneeId ?? null,
    boardColumnId: t.boardColumnId ?? null,
    projectId: t.projectId ?? null,
    parentTaskId: t.parentTaskId ?? null,
    isPrivate: !!t.isPrivate,
    predecessorIds: t.predecessorIds ?? [],
    tagNames: (t.tags ?? []).map((a) => a.name),
    estimatedHours: t.estimatedHours ?? null,
    taskType: t.taskType ?? null,
    sprint: t.sprint ?? null,
    budgetLineId: t.budgetLineId ?? null,
    plannedAmount: t.plannedAmount ?? null,
    ...s
  };
}
function ia({ icon: t, iconTone: s, title: a, note: r, children: o }) {
  return /* @__PURE__ */ e.jsxs("div", { className: Te, children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5 px-4 py-3.5 border-b border-subtle", children: [
      /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${t} text-[12px] ${s}` }),
      /* @__PURE__ */ e.jsx("span", { className: "text-[13px] font-bold text-text-primary", children: a }),
      /* @__PURE__ */ e.jsx("span", { className: "text-[11.5px] text-text-tertiary", children: r })
    ] }),
    o
  ] });
}
function sn({ task: t = {}, readOnly: s = !1 }) {
  const a = ie(), r = t.predecessorIds || [], o = () => {
    var c, g, T;
    return (T = (g = (c = window == null ? void 0 : window.apya) == null ? void 0 : c.platform) == null ? void 0 : g.tasks) == null ? void 0 : T.task;
  }, { data: i = [] } = H({
    queryKey: ["task-dependency-candidates", t.projectId ?? null],
    queryFn: async () => {
      var g;
      const c = await Promise.resolve((g = o()) == null ? void 0 : g.getList({ projectId: t.projectId || void 0, maxResultCount: 1e3 }));
      return (c == null ? void 0 : c.items) ?? [];
    },
    enabled: !!t.id,
    staleTime: 3e4,
    meta: { persist: !1 },
    retry: !1
  }), { data: n = [], isLoading: l } = H({
    queryKey: ["task-dependency-edges", t.projectId ?? null],
    queryFn: async () => {
      var c;
      return await Promise.resolve((c = o()) == null ? void 0 : c.getProjectDependencies(t.projectId || void 0)) ?? [];
    },
    enabled: !!t.id,
    staleTime: 3e4,
    meta: { persist: !1 },
    retry: !1
  }), d = p.useMemo(() => new Map(i.map((c) => [c.id, c])), [i]), u = n.filter((c) => c.predecessorTaskId === t.id).map((c) => c.taskId), b = i.filter((c) => c.id !== t.id && !r.includes(c.id) && !u.includes(c.id)), [f, x] = p.useState(""), { data: h = [], isLoading: m } = H({
    queryKey: ["task-predecessors", t.id, r],
    queryFn: async () => {
      const c = o();
      return c ? Promise.all(
        r.map(
          (g) => Promise.resolve(c.get(g)).catch(() => ({ id: g, title: "(erişilemeyen görev)", status: null, code: "—" }))
        )
      ) : [];
    },
    enabled: r.length > 0,
    staleTime: 3e4,
    meta: { persist: !1 },
    retry: !1
  }), j = async (c) => {
    var g, T, $;
    try {
      await Promise.resolve(o().update(t.id, At(t, {
        predecessorIds: r.filter((M) => M !== c)
      }))), await a.invalidateQueries({ queryKey: ["task-detail", t.id] }), await a.invalidateQueries({ queryKey: ["task-dependency-edges"] }), ($ = (T = (g = window == null ? void 0 : window.abp) == null ? void 0 : g.notify) == null ? void 0 : T.info) == null || $.call(T, "Bağlantı kaldırıldı.");
    } catch (M) {
      F(M, "Bağlantı kaldırılamadı.");
    }
  }, y = async () => {
    var c, g, T;
    if (f)
      try {
        await Promise.resolve(o().update(t.id, At(t, {
          predecessorIds: [...r, f]
        }))), x(""), await a.invalidateQueries({ queryKey: ["task-detail", t.id] }), await a.invalidateQueries({ queryKey: ["task-dependency-edges"] }), (T = (g = (c = window == null ? void 0 : window.abp) == null ? void 0 : c.notify) == null ? void 0 : g.success) == null || T.call(g, "Öncül eklendi.");
      } catch ($) {
        F($, "Öncül eklenemedi.");
      }
  }, N = (c) => {
    var g, T, $;
    return ($ = (T = (g = window == null ? void 0 : window.apya) == null ? void 0 : g.taskDetail) == null ? void 0 : T.open) == null ? void 0 : $.call(T, c);
  };
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-4", children: [
    /* @__PURE__ */ e.jsxs(
      ia,
      {
        icon: "fa-arrow-left-long",
        iconTone: "text-warning",
        title: "Öncül görevler",
        note: "bu görev başlamadan tamamlanmalı",
        children: [
          r.length === 0 ? /* @__PURE__ */ e.jsx(be, { icon: "fa-link", title: "Öncül bağımlılık yok", description: "Bu görevin tanımlı bir öncül bağımlılığı yok." }) : m ? /* @__PURE__ */ e.jsx("p", { className: "m-0 px-4 py-5 text-[12.5px] text-text-tertiary", children: "Yükleniyor…" }) : h.map((c) => {
            const g = c.status == null ? null : ge(c.status);
            return /* @__PURE__ */ e.jsxs(
              "div",
              {
                className: "flex items-center gap-3.5 px-4 py-3 border-t border-subtle first:border-t-0 hover:bg-surface-raised",
                children: [
                  /* @__PURE__ */ e.jsx("span", { className: "shrink-0 font-mono text-[10.5px] font-bold text-text-tertiary", children: c.code || "—" }),
                  /* @__PURE__ */ e.jsx(
                    "button",
                    {
                      type: "button",
                      onClick: () => N(c.id),
                      className: "flex-1 min-w-0 truncate text-left text-[12.5px] font-semibold text-text-primary hover:text-primary cursor-pointer",
                      children: c.title || "Başlıksız görev"
                    }
                  ),
                  g && /* @__PURE__ */ e.jsx(De, { bg: g.bg, fg: g.fg, children: g.label }),
                  !s && /* @__PURE__ */ e.jsx(
                    "button",
                    {
                      type: "button",
                      title: "Bağlantıyı kaldır",
                      "aria-label": `${c.title} bağlantısını kaldır`,
                      onClick: () => j(c.id),
                      className: "flex shrink-0 items-center justify-center h-[26px] w-[26px] rounded-[7px] text-text-tertiary hover:bg-negative-subtle hover:text-negative cursor-pointer",
                      children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-link-slash text-[10px]" })
                    }
                  )
                ]
              },
              c.id
            );
          }),
          !s && /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2 px-4 py-3 border-t border-subtle", children: [
            /* @__PURE__ */ e.jsxs(
              "select",
              {
                "aria-label": "Öncül görev seç",
                value: f,
                onChange: (c) => x(c.target.value),
                className: "flex-1 min-w-0 h-8 px-2.5 rounded-[9px] border border-default bg-surface-base text-text-primary text-[12.5px]",
                children: [
                  /* @__PURE__ */ e.jsx("option", { value: "", children: b.length ? "Öncül görev seçin…" : "Eklenebilecek görev yok" }),
                  b.map((c) => /* @__PURE__ */ e.jsx("option", { value: c.id, children: (c.code ? c.code + " · " : "") + (c.title || "Başlıksız görev") }, c.id))
                ]
              }
            ),
            /* @__PURE__ */ e.jsx(
              "button",
              {
                type: "button",
                onClick: y,
                disabled: !f,
                className: "shrink-0 h-8 px-3.5 rounded-[9px] bg-primary text-white text-[12px] font-bold cursor-pointer hover:bg-primary-hover disabled:opacity-50 disabled:cursor-not-allowed",
                children: "Öncül ekle"
              }
            )
          ] })
        ]
      }
    ),
    /* @__PURE__ */ e.jsx(
      ia,
      {
        icon: "fa-arrow-right-long",
        iconTone: "text-primary",
        title: "Ardıl görevler",
        note: "bu görev bitince başlar",
        children: l ? /* @__PURE__ */ e.jsx("p", { className: "m-0 px-4 py-5 text-[12.5px] text-text-tertiary", children: "Yükleniyor…" }) : u.length === 0 ? /* @__PURE__ */ e.jsx(be, { icon: "fa-diagram-project", title: "Ardıl görev yok", description: "Bu görevi öncül olarak gösteren bir görev yok." }) : u.map((c) => {
          const g = d.get(c), T = g && g.status != null ? ge(g.status) : null;
          return /* @__PURE__ */ e.jsxs(
            "div",
            {
              className: "flex items-center gap-3.5 px-4 py-3 border-t border-subtle first:border-t-0 hover:bg-surface-raised",
              children: [
                /* @__PURE__ */ e.jsx("span", { className: "shrink-0 font-mono text-[10.5px] font-bold text-text-tertiary", children: (g == null ? void 0 : g.code) || "—" }),
                /* @__PURE__ */ e.jsx(
                  "button",
                  {
                    type: "button",
                    onClick: () => N(c),
                    className: "flex-1 min-w-0 truncate text-left text-[12.5px] font-semibold text-text-primary hover:text-primary cursor-pointer",
                    children: (g == null ? void 0 : g.title) || "(erişilemeyen görev)"
                  }
                ),
                T && /* @__PURE__ */ e.jsx(De, { bg: T.bg, fg: T.fg, children: T.label })
              ]
            },
            c
          );
        })
      }
    )
  ] });
}
function Ke() {
  var t, s, a;
  return ((a = (s = (t = window == null ? void 0 : window.apya) == null ? void 0 : t.platform) == null ? void 0 : s.tasks) == null ? void 0 : a.task) || null;
}
function rn(t) {
  const s = ie(), a = ["task-timelogs", t], r = ["task-active-timelog"], o = H({
    queryKey: a,
    queryFn: () => {
      var u;
      return Promise.resolve((u = Ke()) == null ? void 0 : u.getTimeLogs(t));
    },
    enabled: !!t && !!Ke(),
    staleTime: 15e3,
    meta: { persist: !1 },
    retry: !1
  }), i = H({
    queryKey: r,
    /* Kayıt yokken uç 204 döner, proxy undefined çözer; TanStack v5 undefined'ı
       hata sayıp önceki çalışan kaydı ekranda bırakır (sayaç durmazdı). */
    queryFn: () => {
      var u;
      return Promise.resolve((u = Ke()) == null ? void 0 : u.getActiveTimeLog()).then((b) => b ?? null);
    },
    enabled: !!Ke(),
    staleTime: 5e3,
    /* Canlı sayaç kanbandan da başlatılıp durduruluyor; açılışlar arasında taşınmaz. */
    meta: { persist: !1 },
    retry: !1
  }), n = () => {
    s.invalidateQueries({ queryKey: a }), s.invalidateQueries({ queryKey: r });
  }, l = ae({
    mutationFn: () => {
      var u;
      return Promise.resolve((u = Ke()) == null ? void 0 : u.startTimeTracking(t));
    },
    onSuccess: n
  }), d = ae({
    mutationFn: () => {
      var u;
      return Promise.resolve((u = Ke()) == null ? void 0 : u.stopTimeTracking(t));
    },
    onSuccess: n
  });
  return {
    logs: o.data ?? [],
    isLoading: o.isLoading,
    activeLog: i.data ?? null,
    start: l.mutateAsync,
    stop: d.mutateAsync,
    isMutating: l.isPending || d.isPending
  };
}
function la(t) {
  return t ? new Intl.DateTimeFormat("tr-TR", { day: "2-digit", month: "2-digit", hour: "2-digit", minute: "2-digit" }).format(new Date(t)) : "—";
}
function nn({ taskId: t, task: s = {} }) {
  const a = rn(t), r = a.activeLog && a.activeLog.taskId === t ? a.activeLog : null, [o, i] = p.useState(() => Date.now());
  p.useEffect(() => {
    if (!r) return;
    const m = setInterval(() => i(Date.now()), 1e3);
    return () => clearInterval(m);
  }, [r]);
  const n = r ? Math.max(0, Math.floor((o - new Date(r.startTime).getTime()) / 1e3)) : 0, d = a.logs.reduce((m, j) => m + (j.secondsSpent || 0), 0) + n, u = (s == null ? void 0 : s.estimatedHours) ?? null, b = u ? u * 3600 : 0, f = b ? Math.min(100, Math.round(d / b * 100)) : 0, x = b ? Math.max(0, b - d) : 0, h = async () => {
    try {
      r ? await a.stop() : await a.start();
    } catch (m) {
      F(m, "Zaman takibi güncellenemedi.");
    }
  };
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-4", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-5 flex-wrap p-[22px] rounded-2xl border border-subtle bg-surface-base shadow-xs", children: [
      /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-[18px]", children: [
        /* @__PURE__ */ e.jsx(
          "button",
          {
            type: "button",
            onClick: h,
            disabled: a.isMutating,
            "aria-label": r ? "Sayacı durdur" : "Süre başlat",
            className: `flex shrink-0 items-center justify-center h-[58px] w-[58px] rounded-full text-white shadow-md cursor-pointer disabled:opacity-60 ${r ? "bg-negative" : "bg-success"}`,
            children: /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${a.isMutating ? "fa-circle-notch fa-spin" : r ? "fa-pause" : "fa-play"} text-[19px]` })
          }
        ),
        /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-[3px]", children: [
          /* @__PURE__ */ e.jsx(
            "span",
            {
              className: "font-mono text-[32px] font-bold tracking-[-.03em] text-text-primary",
              style: { fontVariantNumeric: "tabular-nums" },
              children: ar(d)
            }
          ),
          /* @__PURE__ */ e.jsx("span", { className: "text-[12px] font-medium text-text-tertiary", children: r ? "Kayıt sürüyor" : "Sayaç duraklatıldı" })
        ] })
      ] }),
      b > 0 && /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-2.5 min-w-[230px] flex-1 max-w-[340px]", children: [
        /* @__PURE__ */ e.jsxs("div", { className: "flex items-baseline justify-between", children: [
          /* @__PURE__ */ e.jsx("span", { className: "text-[11.5px] font-bold text-text-secondary", children: "Tahmin kullanımı" }),
          /* @__PURE__ */ e.jsxs("span", { className: "font-mono text-[12.5px] font-bold text-text-primary", children: [
            vt(d),
            " / ",
            u,
            "s"
          ] })
        ] }),
        /* @__PURE__ */ e.jsx("div", { className: "h-2 rounded-full bg-neutral-subtle overflow-hidden", children: /* @__PURE__ */ e.jsx("div", { className: "h-full rounded-full bg-warning", style: { width: `${f}%` } }) }),
        /* @__PURE__ */ e.jsxs("span", { className: "text-[11px] text-text-tertiary", children: [
          "Kalan tahmini süre: ",
          vt(x)
        ] })
      ] })
    ] }),
    /* @__PURE__ */ e.jsxs("div", { className: Te, children: [
      /* @__PURE__ */ e.jsx(Xe, { title: "Zaman kayıtları" }),
      a.isLoading ? /* @__PURE__ */ e.jsx("p", { className: "m-0 px-4 py-5 text-[12.5px] text-text-tertiary", children: "Yükleniyor…" }) : a.logs.length === 0 ? /* @__PURE__ */ e.jsx(
        be,
        {
          icon: "fa-stopwatch",
          title: "Henüz zaman kaydı yok",
          description: "Soldaki yeşil düğmeyle sayacı çalıştırın; durdurduğunuzda kayıt buraya düşer."
        }
      ) : a.logs.map((m) => {
        const j = !m.endTime;
        return /* @__PURE__ */ e.jsxs(
          "div",
          {
            className: "flex items-center gap-3.5 px-4 py-3 border-t border-subtle first:border-t-0 hover:bg-surface-raised",
            children: [
              /* @__PURE__ */ e.jsx(yt, { name: m.userName, size: 26 }),
              /* @__PURE__ */ e.jsx("span", { className: "flex-1 min-w-0 truncate text-[12.5px] text-text-primary", children: m.note || m.userName || "Kullanıcı" }),
              /* @__PURE__ */ e.jsxs("span", { className: "shrink-0 font-mono text-[11px] text-text-tertiary lt-860:hidden", children: [
                la(m.startTime),
                " → ",
                j ? "sürüyor" : la(m.endTime)
              ] }),
              /* @__PURE__ */ e.jsx("span", { className: "shrink-0 font-mono text-[12.5px] font-bold text-text-primary", children: j ? "Aktif" : vt(m.secondsSpent || 0) })
            ]
          },
          m.id
        );
      })
    ] })
  ] });
}
const at = [
  {
    code: "general",
    title: "Genel",
    icon: "fa-circle-info",
    category: "gorev",
    isCore: !0,
    order: 0,
    permission: null,
    implemented: !0,
    component: null,
    surfaces: ["task"]
  },
  {
    code: "subtasks",
    title: "Alt Görevler",
    icon: "fa-list-check",
    category: "gorev",
    isCore: !0,
    order: 1,
    permission: null,
    implemented: !0,
    component: sr,
    surfaces: ["task"]
  },
  {
    code: "files",
    title: "Dosyalar",
    icon: "fa-paperclip",
    category: "gorev",
    isCore: !0,
    order: 2,
    permission: null,
    implemented: !0,
    component: ir,
    surfaces: ["task"]
  },
  {
    // Alt görevlerin tablo/kanban görünümleri ve tarih takvimi — üçü de
    // görevin kendi `subTasks` koleksiyonundan beslenir, ek uç YOK.
    code: "subtask-table",
    title: "Tablo",
    icon: "fa-table",
    category: "gorev",
    isCore: !1,
    order: 6,
    permission: null,
    implemented: !0,
    component: Kr,
    surfaces: ["task"]
  },
  {
    code: "subtask-board",
    title: "Kanban",
    icon: "fa-table-columns",
    category: "gorev",
    isCore: !1,
    order: 7,
    permission: null,
    implemented: !0,
    component: Mr,
    surfaces: ["task"]
  },
  {
    code: "calendar",
    title: "Takvim",
    icon: "fa-calendar-days",
    category: "gorev",
    isCore: !1,
    order: 8,
    permission: null,
    implemented: !0,
    component: _r,
    surfaces: ["task", "project", "tasks"]
  },
  {
    code: "checklist",
    title: "Kontrol Listesi",
    icon: "fa-square-check",
    category: "gorev",
    isCore: !1,
    order: 10,
    permission: null,
    implemented: !0,
    component: or,
    surfaces: ["task", "project"]
  },
  {
    code: "gantt",
    title: "Gantt",
    icon: "fa-bars-staggered",
    category: "gorev",
    isCore: !1,
    order: 11,
    permission: null,
    implemented: !0,
    component: an,
    surfaces: ["task", "project", "tasks"]
  },
  {
    code: "dependencies",
    title: "Bağımlılıklar",
    icon: "fa-link",
    category: "gorev",
    isCore: !1,
    order: 12,
    permission: null,
    implemented: !0,
    component: sn,
    surfaces: ["task", "project"]
  },
  {
    // SABİT SEKME (2026-12-06, kullanıcı kararı): her görevde Genel → Alt
    // Görevler → Dosyalar → Finans. Yalnız finans tarafında bir yetkisi olana
    // görünür (`anyPermission`) — sekmenin gösterdiği gider/gelir/fatura ve
    // bütçe kalemi bu izinlerle gelir; hiçbiri yoksa sekme boş kalırdı.
    // Daha önce "＋" ile eklenmiş atama satırları zararsız: çekirdek sekme
    // atamaya bakmaz.
    code: "finance",
    title: "Finans",
    icon: "fa-coins",
    category: "finans",
    isCore: !0,
    order: 3,
    permission: null,
    anyPermission: [
      "Platform.Expenses",
      "Platform.Incomes",
      "Platform.Invoices",
      "Platform.Projects.ViewBudget"
    ],
    implemented: !0,
    component: Fr,
    // Proje ve /Tasks yüzeylerinde Finans katalog modülü değil SABİT sekme
    // (bütçe kapılı) — o yüzden yalnız 'task'.
    surfaces: ["task"]
  },
  {
    code: "history",
    title: "Geçmiş",
    icon: "fa-clock-rotate-left",
    category: "gecmis",
    isCore: !1,
    order: 14,
    permission: null,
    implemented: !0,
    component: br,
    surfaces: ["task", "project"]
  },
  {
    code: "activity",
    title: "Aktiviteler",
    icon: "fa-timeline",
    category: "gecmis",
    isCore: !1,
    order: 15,
    permission: null,
    implemented: !0,
    component: mr,
    hidden: !0
    // GİZLİ (2026-09-03) — bkz. dosya sonundaki not
  },
  {
    code: "comments",
    title: "Yorumlar",
    icon: "fa-comments",
    category: "iletisim",
    isCore: !1,
    order: 20,
    permission: null,
    implemented: !0,
    component: cr,
    hidden: !0
    // GİZLİ (2026-09-03) — bkz. dosya sonundaki not
  },
  {
    // Ekip dışına açılan süreli linkler. permission dolu olduğu için "+" picker'da
    // yalnız yetkisi olana görünür; sekmenin kendisi de yetkiyi ayrıca kontrol eder
    // (izin sonradan alınmış bir görevde sekme atanmış kalabilir).
    code: "sharing",
    title: "Dış Paylaşım",
    icon: "fa-share-nodes",
    category: "iletisim",
    isCore: !1,
    order: 25,
    permission: "Platform.Tasks.ShareExternally",
    implemented: !0,
    component: ur,
    surfaces: ["task"]
  },
  {
    code: "risks",
    title: "Riskler",
    icon: "fa-triangle-exclamation",
    category: "gorev",
    isCore: !1,
    order: 21,
    permission: null,
    implemented: !0,
    component: null,
    hidden: !0
    // GİZLİ (2026-09-03) — bkz. dosya sonundaki not
  },
  {
    // component yok: onay akışı backend'i gelene kadar "yapım aşamasında" boş
    // durumu gösterilir (featureCatalogV3 UNBUILT_CODES).
    code: "approvals",
    title: "Onaylar",
    icon: "fa-stamp",
    category: "gorev",
    isCore: !1,
    order: 22,
    permission: null,
    implemented: !0,
    component: null,
    hidden: !0
    // GİZLİ (2026-09-03) — bkz. dosya sonundaki not
  },
  {
    code: "time-tracking",
    title: "Zaman Takibi",
    icon: "fa-stopwatch",
    category: "gorev",
    isCore: !1,
    order: 23,
    permission: null,
    implemented: !0,
    component: nn,
    surfaces: ["task"]
  },
  {
    code: "dashboard",
    title: "Gösterge Paneli",
    icon: "fa-chart-pie",
    category: "gorev",
    isCore: !1,
    order: 24,
    permission: null,
    implemented: !0,
    component: null,
    hidden: !0,
    // GİZLİ (2026-09-03) — bkz. dosya sonundaki not
    // `hidden` yalnız GÖREV DETAYI yüzeyini kapatır; /Tasks'ta Gösterge
    // Paneli sabit pano olarak zaten var, proje yüzeyi PR-2'de açılacak.
    surfaces: ["project", "tasks"]
  },
  {
    code: "ai",
    title: "Yapay Zeka",
    icon: "apya-ai-icon",
    category: "ileri",
    isCore: !1,
    order: 30,
    permission: null,
    // component yok: LLM entegrasyonu gelene kadar boş durum (UNBUILT_CODES).
    implemented: !0,
    component: null,
    hidden: !0
    // GİZLİ (2026-09-03) — bkz. dosya sonundaki not
  },
  {
    code: "custom-fields",
    title: "Özel Alanlar",
    icon: "fa-square-plus",
    category: "ileri",
    isCore: !1,
    order: 31,
    permission: null,
    implemented: !0,
    component: null,
    hidden: !0
    // GİZLİ (2026-09-03) — bkz. dosya sonundaki not
  },
  {
    code: "automations",
    title: "Otomasyonlar",
    icon: "fa-gears",
    category: "ileri",
    isCore: !1,
    order: 32,
    permission: null,
    // component yok: kural motoru gelene kadar boş durum (UNBUILT_CODES).
    implemented: !0,
    component: null,
    hidden: !0
    // GİZLİ (2026-09-03) — bkz. dosya sonundaki not
  },
  {
    code: "emails",
    title: "E-postalar",
    icon: "fa-envelope",
    category: "iletisim",
    isCore: !1,
    order: 33,
    permission: null,
    implemented: !0,
    component: null,
    hidden: !0
    // GİZLİ (2026-09-03) — bkz. dosya sonundaki not
  },
  {
    // Göreve bağlı zengin metin belgeleri (TaskDocument tablosu). Dosya
    // ekinden ayrıdır: ek yüklenen dosyayı, belge yazılan metni saklar.
    code: "documents",
    title: "Belge",
    icon: "fa-file-lines",
    category: "gorev",
    isCore: !1,
    order: 9,
    permission: null,
    implemented: !0,
    component: Qr,
    surfaces: ["task", "project"]
  },
  {
    // Form KOPYALANMAZ: Form Yönetimi'ndeki bir AppDocument'e bağ kurulur.
    // Yanıtlar görev bağlamıyla (AppResponse.TaskId) toplanır.
    code: "forms",
    title: "Form",
    icon: "fa-clipboard-list",
    category: "gorev",
    isCore: !1,
    order: 9.5,
    permission: null,
    implemented: !0,
    component: en,
    surfaces: ["task", "project"]
  },
  {
    code: "gallery",
    title: "Dosya Galerisi",
    icon: "fa-image",
    category: "finans",
    isCore: !1,
    order: 34,
    permission: null,
    implemented: !0,
    component: Ar,
    surfaces: ["task", "project", "tasks"]
  }
];
function Va(t = []) {
  const s = new Set(t);
  return at.filter((a) => !a.hidden).filter((a) => a.implemented && (a.isCore || s.has(a.code))).filter((a) => !a.anyPermission || a.anyPermission.some((r) => ne(r))).sort((a, r) => a.order - r.order);
}
function Oa(t = []) {
  const s = new Set(t);
  return at.filter((a) => !a.hidden).filter((a) => !a.isCore).filter((a) => !a.permission || ne(a.permission)).map((a) => ({ ...a, isAssigned: s.has(a.code) })).sort((a, r) => a.order - r.order);
}
let it = null;
const xt = /* @__PURE__ */ new Set(), Ct = /* @__PURE__ */ new Set();
let lt = !1;
function oa() {
  xt.forEach((t) => t());
}
function ln(t) {
  return typeof t == "string" && t ? t : t && typeof t == "object" && typeof t.id == "string" && t.id ? t.id : null;
}
const W = {
  open(t) {
    const s = ln(t);
    s && (it = s, oa());
  },
  close() {
    it = null, oa();
  },
  subscribe(t) {
    return xt.add(t), () => xt.delete(t);
  },
  getSnapshot() {
    return it;
  },
  /** abp.ModalManager.onResult sözleşmesi — kanban/datatable tazelemesi için. */
  onResult(t) {
    typeof t == "function" && Ct.add(t);
  },
  emitResult() {
    lt = !1, Ct.forEach((t) => t());
  },
  /** Adada bir yazma oldu ya da başladı — kapanışta liste/kanban tazelensin. */
  markChanged() {
    lt = !0;
  },
  /** Yalnız yazma olduysa sonuç yayınlar: salt bakıp kapatmak sayfayı yeniden yüklemez.
      'this' kullanılmaz; metot referansla da geçirilebilir. */
  emitResultIfChanged() {
    lt && W.emitResult();
  },
  /** Yalnız testler için. */
  reset() {
    it = null, lt = !1, xt.clear(), Ct.clear();
  }
}, ca = "apya.taskDetail.fullscreen";
function Qa({ taskId: t, presentation: s = "modal", onClose: a }) {
  const [r, o] = p.useState(t), [i, n] = p.useState([]), { data: l, isPending: d, isError: u, refetch: b } = Rt(r), f = $a(), x = za(l), h = La(), m = Ka(r), [j, y] = p.useState("general"), [N, c] = p.useState(!1), g = Me.useRef(null), T = p.useMemo(
    () => Va(m.assignedCodes),
    [m.assignedCodes]
  ), $ = p.useMemo(
    () => Oa(m.assignedCodes),
    [m.assignedCodes]
  ), M = T.find((k) => k.code === j) ?? T[0];
  Me.useEffect(() => {
    M.code !== j && y(M.code);
  }, [M, j]);
  const se = M == null ? void 0 : M.component, I = ie(), [O, R] = p.useState(
    () => {
      var k;
      return ((k = window.localStorage) == null ? void 0 : k.getItem(ca)) === "1";
    }
  ), [z, q] = p.useState(!1), [U, _] = p.useState(!1), G = p.useCallback(() => {
    Gt(), a == null || a();
  }, [a]);
  Fa(s === "page" ? null : t, G), Me.useEffect(() => {
    x.isDirty ? f.markDirty() : f.markClean();
  });
  const Q = p.useCallback(() => {
    z || (_(!1), f.requestClose(G));
  }, [f, G, z]), Z = p.useCallback(() => {
    R((k) => {
      var K;
      const E = !k;
      return (K = window.localStorage) == null || K.setItem(ca, E ? "1" : "0"), E;
    });
  }, []), P = ne("Platform.Tasks.Delete"), [L, J] = p.useState(!1), [me, de] = p.useState(!1), te = p.useCallback(async () => {
    var k, E, K;
    de(!0);
    try {
      await Promise.resolve(window.apya.platform.tasks.task.delete(r)), (K = (E = (k = window == null ? void 0 : window.abp) == null ? void 0 : k.notify) == null ? void 0 : E.info) == null || K.call(E, "Başarıyla silindi."), J(!1), f.markClean(), G();
    } catch (ee) {
      F(ee, "Görev silinemedi.");
    } finally {
      de(!1);
    }
  }, [r, f, G]), oe = p.useCallback(async () => {
    var k, E, K;
    if (!x.validate()) return !1;
    q(!0);
    try {
      return await Promise.resolve(
        window.apya.platform.tasks.task.update(r, x.toUpdateDto())
      ), await I.invalidateQueries({ queryKey: ["task-detail", r] }), W.emitResult(), (K = (E = (k = window == null ? void 0 : window.abp) == null ? void 0 : k.notify) == null ? void 0 : E.success) == null || K.call(E, "Kaydedildi."), !0;
    } catch (ee) {
      return F(ee, "Kaydedilemedi."), !1;
    } finally {
      q(!1);
    }
  }, [r, x, f, I]), D = p.useCallback(() => {
    oe();
  }, [oe]), X = p.useCallback(async () => {
    if (_(!1), !x.validate()) {
      f.resolvePendingClose("stay"), y("general");
      return;
    }
    await oe() ? f.resolvePendingClose("saved") : _(!0);
  }, [f, x, oe]), B = p.useCallback((k, E) => {
    f.requestClose(() => {
      n((K) => [...K, { id: r, title: (l == null ? void 0 : l.title) ?? "" }]), o(k), y("general"), f.markClean();
    });
  }, [f, r, l]), ce = p.useCallback((k) => {
    f.requestClose(() => {
      n((E) => {
        const K = E.findIndex((ee) => ee.id === k);
        return K === -1 ? E : E.slice(0, K);
      }), o(k), y("general"), f.markClean();
    });
  }, [f]), C = p.useCallback(async (k) => {
    try {
      await m.addFeature(k), y(k), c(!1);
    } catch (E) {
      F(E, "Özellik eklenemedi.");
    }
  }, [m]), Y = p.useCallback(async (k) => {
    try {
      await m.removeFeature(k), y((E) => E === k ? "general" : E);
    } catch (E) {
      F(E, "Özellik kaldırılamadı.");
    }
  }, [m]);
  Me.useEffect(() => {
    if (!N) return;
    const k = (K) => {
      g.current && !g.current.contains(K.target) && c(!1);
    }, E = (K) => {
      K.key === "Escape" && c(!1);
    };
    return document.addEventListener("mousedown", k), document.addEventListener("keydown", E), () => {
      document.removeEventListener("mousedown", k), document.removeEventListener("keydown", E);
    };
  }, [N]);
  const V = d ? /* @__PURE__ */ e.jsxs("div", { "aria-label": "Görev yükleniyor", "aria-busy": "true", className: "space-y-3", children: [
    /* @__PURE__ */ e.jsx(Ce, { className: "h-6 w-1/3" }),
    /* @__PURE__ */ e.jsx(Ce, { className: "h-24 w-full" }),
    /* @__PURE__ */ e.jsx(Ce, { className: "h-24 w-full" })
  ] }) : u && !l ? /* @__PURE__ */ e.jsxs("div", { className: "grid place-items-center gap-3 py-[var(--apya-space-12)] text-center", children: [
    /* @__PURE__ */ e.jsx("i", { className: "fa fa-triangle-exclamation text-2xl text-text-tertiary", "aria-hidden": "true" }),
    /* @__PURE__ */ e.jsx("p", { className: "text-text-secondary", children: "Görev yüklenemedi. Erişim yetkiniz olmayabilir." }),
    /* @__PURE__ */ e.jsx(re, { variant: "ghost", onClick: () => b(), children: "Tekrar dene" })
  ] }) : /* @__PURE__ */ e.jsxs("div", { className: "flex min-h-0 flex-col gap-[var(--apya-space-4)]", children: [
    /* @__PURE__ */ e.jsx(
      Ws,
      {
        trail: i,
        current: { id: r, title: (l == null ? void 0 : l.title) ?? "" },
        onNavigate: ce
      }
    ),
    /* @__PURE__ */ e.jsxs("div", { className: "relative", ref: g, children: [
      /* @__PURE__ */ e.jsx(
        Os,
        {
          tabs: T,
          activeCode: M.code,
          onSelect: (k) => {
            y(k), c(!1);
          },
          onOpenPicker: () => c((k) => !k),
          pickerOpen: N
        }
      ),
      N && /* @__PURE__ */ e.jsx(
        Hs,
        {
          entries: $,
          busyCode: m.isMutating ? m.mutatingCode : null,
          onAdd: C,
          onRemove: Y
        }
      )
    ] }),
    /* @__PURE__ */ e.jsxs(
      "div",
      {
        role: "tabpanel",
        id: "task-feature-tabpanel",
        "aria-labelledby": `task-tab-${M.code}`,
        className: "grid gap-[var(--apya-space-5)] tablet:grid-cols-[2fr_1fr]",
        children: [
          M.code === "general" ? /* @__PURE__ */ e.jsx(
            Ys,
            {
              values: x.values,
              errors: x.errors,
              onFieldChange: x.setField,
              assigneeOptions: h.options,
              isLoadingAssignees: h.isLoading
            }
          ) : /* @__PURE__ */ e.jsx(p.Suspense, { fallback: /* @__PURE__ */ e.jsx(Ce, { className: "h-24 w-full" }), children: se && /* @__PURE__ */ e.jsx(
            se,
            {
              taskId: r,
              task: l,
              form: x,
              onOpenSubtask: B
            }
          ) }),
          /* @__PURE__ */ e.jsx(
            _s,
            {
              task: l,
              creatorName: h.nameById.get(l.creatorId),
              lastModifierName: h.nameById.get(l.lastModifierId)
            }
          )
        ]
      }
    )
  ] }), v = s === "page" ? zs : As;
  return /* @__PURE__ */ e.jsxs(
    v,
    {
      open: !0,
      fullscreen: O,
      onRequestClose: Q,
      title: l ? `Görev Detayı: ${l.title}` : "Görev Detayı",
      header: /* @__PURE__ */ e.jsx(
        Ks,
        {
          task: l ?? { title: "Yükleniyor…" },
          canDelete: P,
          fullscreen: O,
          onToggleFullscreen: Z,
          onClose: Q,
          onDelete: () => J(!0)
        }
      ),
      footer: /* @__PURE__ */ e.jsx(
        Rs,
        {
          lastSavedAt: l == null ? void 0 : l.lastModificationTime,
          isDirty: f.isDirty,
          isSaving: z,
          onCancel: Q,
          onSave: D
        }
      ),
      children: [
        V,
        /* @__PURE__ */ e.jsx(
          Kt,
          {
            open: f.pendingClose,
            isSaving: z,
            errorText: U ? xe("Common:Unsaved:SaveFailed", "Kaydedilemedi. Düzenlemeye dönebilir ya da değişiklikleri atabilirsiniz.") : void 0,
            onStay: () => {
              _(!1), f.resolvePendingClose("stay");
            },
            onDiscard: () => {
              _(!1), x.reset(), f.resolvePendingClose("discard");
            },
            onSave: X
          }
        ),
        L && /* @__PURE__ */ e.jsx(
          on,
          {
            taskTitle: (l == null ? void 0 : l.title) ?? "",
            busy: me,
            onCancel: () => J(!1),
            onConfirm: te
          }
        )
      ]
    }
  );
}
function on({ taskTitle: t, busy: s, onCancel: a, onConfirm: r }) {
  const [o, i] = p.useState(""), n = o.trim() === "SİL";
  return /* @__PURE__ */ e.jsxs(
    cn,
    {
      label: "Görev silinecek",
      title: "Görev silinecek",
      description: /* @__PURE__ */ e.jsxs(e.Fragment, { children: [
        /* @__PURE__ */ e.jsx("strong", { className: "text-text-primary", children: t }),
        " kalıcı olarak silinecek. Onaylamak için aşağıya ",
        /* @__PURE__ */ e.jsx("strong", { children: "SİL" }),
        " yazın."
      ] }),
      actions: /* @__PURE__ */ e.jsxs(e.Fragment, { children: [
        /* @__PURE__ */ e.jsx(re, { variant: "secondary", onClick: a, disabled: s, children: "İptal" }),
        /* @__PURE__ */ e.jsx(
          re,
          {
            variant: "destructive",
            onClick: r,
            disabled: !n,
            isLoading: s,
            loadingText: "Siliniyor…",
            children: "Evet, sil"
          }
        )
      ] }),
      children: [
        /* @__PURE__ */ e.jsx("label", { htmlFor: "delete-confirm", className: "sr-only", children: "Onay metni" }),
        /* @__PURE__ */ e.jsx(
          "input",
          {
            id: "delete-confirm",
            value: o,
            onChange: (l) => i(l.target.value),
            placeholder: "SİL",
            autoComplete: "off",
            className: "mt-[var(--apya-space-4)] w-full rounded-md border border-default bg-surface-base px-3 py-2 text-sm text-text-primary focus-visible:border-border-focus focus-visible:outline-none focus-visible:shadow-focus"
          }
        )
      ]
    }
  );
}
function cn({ label: t, title: s, description: a, children: r, actions: o }) {
  return /* @__PURE__ */ e.jsx(
    "div",
    {
      role: "alertdialog",
      "aria-modal": "true",
      "aria-label": t,
      className: "absolute inset-0 z-popover grid place-items-center bg-surface-overlay p-4",
      children: /* @__PURE__ */ e.jsxs("div", { className: "w-full max-w-md rounded-xl border border-default bg-surface-elevated p-[var(--apya-space-5)] shadow-xl", children: [
        /* @__PURE__ */ e.jsx("h3", { className: "text-base font-semibold text-text-primary", children: s }),
        /* @__PURE__ */ e.jsx("p", { className: "mt-2 text-sm text-text-secondary", children: a }),
        r,
        /* @__PURE__ */ e.jsx("div", { className: "mt-[var(--apya-space-5)] flex justify-end gap-2", children: o })
      ] })
    }
  );
}
const dn = [
  { value: !1, icon: "fa-globe", title: "Herkese açık", desc: "Görevi, erişimi olan tüm ekip üyeleri görebilir." },
  { value: !0, icon: "fa-lock", title: "Özel görev", desc: "Görev gizli işaretlenir; yalnızca yetkili kullanıcılar erişir." }
];
function xn({ isPrivate: t = !1, onChange: s = () => {
}, disabled: a = !1 }) {
  const r = !!t, [o, i] = p.useState(null);
  return /* @__PURE__ */ e.jsxs(Ie, { modal: !0, children: [
    /* @__PURE__ */ e.jsx(Fe, { asChild: !0, children: /* @__PURE__ */ e.jsxs(
      "button",
      {
        ref: i,
        type: "button",
        disabled: a,
        className: `flex items-center gap-2 px-3 py-1.5 rounded-[var(--apya-radius-full)] bg-surface-base border border-subtle text-[13px] font-medium text-text-secondary transition-all shadow-sm ${a ? "cursor-default" : "cursor-pointer hover:bg-surface-hover hover:border-default"}`,
        children: [
          /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${r ? "fa-lock" : "fa-globe"} text-[11px] text-text-tertiary` }),
          /* @__PURE__ */ e.jsx("span", { children: r ? "Özel görev" : "Herkese açık" }),
          !a && /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-chevron-down text-[10px] ml-0.5 text-text-tertiary" })
        ]
      }
    ) }),
    /* @__PURE__ */ e.jsx(Ae, { container: Re(o), children: /* @__PURE__ */ e.jsxs(
      ze,
      {
        sideOffset: 8,
        align: "end",
        className: "z-50 w-[360px] rounded-2xl border border-subtle bg-surface-base p-4 shadow-float animate-in fade-in-50 zoom-in-95",
        children: [
          /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2 border-b border-subtle pb-3 mb-3", children: [
            /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-shield-halved text-primary text-base" }),
            /* @__PURE__ */ e.jsx("h3", { className: "text-[14px] font-bold text-text-primary", children: "Görünürlük" })
          ] }),
          /* @__PURE__ */ e.jsx("div", { className: "flex flex-col gap-2", children: dn.map((n) => {
            const l = r === n.value;
            return /* @__PURE__ */ e.jsxs(
              "button",
              {
                type: "button",
                onClick: () => s(n.value),
                className: `flex items-start gap-3 p-3 rounded-xl border text-left transition-colors ${l ? "border-primary bg-primary-subtle/40" : "border-subtle hover:bg-surface-hover"}`,
                children: [
                  /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${n.icon} text-base mt-0.5 ${l ? "text-primary" : "text-text-tertiary"}` }),
                  /* @__PURE__ */ e.jsxs("div", { className: "min-w-0", children: [
                    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2", children: [
                      /* @__PURE__ */ e.jsx("h4", { className: "text-[13px] font-semibold text-text-primary", children: n.title }),
                      l && /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-check text-xs text-primary" })
                    ] }),
                    /* @__PURE__ */ e.jsx("p", { className: "text-[12px] text-text-tertiary mt-0.5", children: n.desc })
                  ] })
                ]
              },
              String(n.value)
            );
          }) }),
          /* @__PURE__ */ e.jsx("p", { className: "text-[11px] text-text-tertiary mt-3", children: "Değişiklik “Kaydet” ile uygulanır." }),
          /* @__PURE__ */ e.jsx(Ss, { className: "fill-surface-base stroke-subtle" })
        ]
      }
    ) })
  ] });
}
const da = "z-popover rounded-[13px] border border-default bg-surface-elevated p-1.5 shadow-float animate-fade-in-fast max-h-[var(--radix-popover-content-available-height)] overflow-y-auto", un = "flex items-center gap-[11px] w-full px-[9px] py-2 rounded-[9px] text-[12.5px] font-medium text-left cursor-pointer hover:bg-surface-hover", mn = [
  { what: "Kaydet", key: "Ctrl S" },
  { what: "Yorum gönder", key: "Ctrl ↵" },
  { what: "Kapat / iptal", key: "Esc" }
];
function pn({ children: t }) {
  return /* @__PURE__ */ e.jsx(Mt, { asChild: !0, children: t });
}
function fn({ children: t }) {
  return /* @__PURE__ */ e.jsx("kbd", { className: "inline-flex items-center h-[19px] px-1.5 rounded-[5px] border border-default border-b-2 bg-neutral-subtle font-mono text-[10px] font-semibold text-text-secondary", children: t });
}
function hn({
  task: t = {},
  presentation: s = "modal",
  onClose: a,
  isFullscreen: r,
  onToggleFullscreen: o,
  onFieldChange: i = () => {
  },
  statusValue: n,
  /* Projenin kanban kolonları (useBoardColumns): özel kolon da bir durum seçeneğidir. */
  boardColumns: l,
  boardColumnValue: d,
  titleValue: u,
  /* Doğrulama hatası (useTaskForm.errors.title): başlığın altında gösterilir. */
  titleError: b,
  isPrivateValue: f,
  isFavorite: x,
  onToggleFavorite: h,
  isWatched: m,
  onToggleWatch: j,
  onDuplicate: y,
  onCancelTask: N,
  onDelete: c,
  onOpenTransfer: g,
  onExportPdf: T,
  /* Yetki (root hesaplar; sunucudaki EnsureCanMutateTaskAsync ile aynı kural). Eskiden
     menü ve alanlar herkese açıktı, yetkisiz kullanıcı tıklayınca 403 alıyordu. */
  canEdit: $ = !0,
  canChangeStatus: M = !0,
  canDelete: se = !0
}) {
  const [I, O] = p.useState(!1), [R, z] = p.useState(null), [q, U] = p.useState(!1), _ = p.useRef(null), G = p.useId(), Q = Re(R), Z = n ?? t.status, P = ws(l), L = ks(
    P,
    Z,
    d === void 0 ? t.boardColumnId : d
  ), J = { ...ge(Z), ...L ? { label: L.label } : {} }, me = (B) => {
    i("status", B.status), i("boardColumnId", B.boardColumnId);
  }, de = t.code || "GRV-—", te = () => {
    var B;
    (B = navigator.clipboard) == null || B.writeText(de), O(!0), setTimeout(() => O(!1), 1800);
  }, oe = () => {
    var B, ce, C, Y;
    (B = navigator.clipboard) == null || B.writeText(`${window.location.origin}/Tasks?task=${t.id || ""}`), (Y = (C = (ce = window == null ? void 0 : window.abp) == null ? void 0 : ce.notify) == null ? void 0 : C.success) == null || Y.call(C, "Görev bağlantısı panoya kopyalandı.");
  }, D = (B) => () => {
    U(!1), B == null || B();
  }, X = [
    { label: "Bağlantıyı kopyala", icon: "fa-link", onClick: D(oe) },
    { label: "Çoğalt", icon: "fa-copy", allowed: $, onClick: D(y) },
    { label: "Başka projeye kopyala", icon: "fa-clone", allowed: $, onClick: D(() => g == null ? void 0 : g("copy")) },
    { label: "Taşı (başka proje)", icon: "fa-right-left", separator: !0, allowed: $, onClick: D(() => g == null ? void 0 : g("move")) },
    { label: m ? "Takibi bırak" : "Takip et", icon: "fa-eye", onClick: D(j) },
    { label: "Görevi iptal et", icon: "fa-ban", separator: !0, allowed: M && t.status !== 0, onClick: D(N) },
    { label: "Yazdır", icon: "fa-print", kbd: "Ctrl P", onClick: D(() => window.print()) },
    { label: "PDF olarak dışa aktar", icon: "fa-file-pdf", onClick: D(T) },
    { label: "Sil", icon: "fa-trash-can", separator: !0, danger: !0, allowed: se, onClick: D(c) }
  ].filter((B) => B.allowed !== !1);
  return /* @__PURE__ */ e.jsxs("header", { ref: z, className: "shrink-0 px-6 lt-860:px-4 pt-3 pb-2.5 border-b border-subtle bg-surface-base", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-start justify-between gap-4", children: [
      /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2 flex-wrap min-w-0 flex-1", children: [
        /* @__PURE__ */ e.jsxs(
          "button",
          {
            type: "button",
            onClick: te,
            title: "Kodu kopyala",
            className: "flex items-center gap-1.5 h-[26px] px-[9px] rounded-[7px] border border-primary bg-primary-subtle text-primary font-mono text-[11px] font-bold tracking-[.04em] cursor-pointer",
            children: [
              /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-hashtag text-[9px] opacity-70" }),
              /* @__PURE__ */ e.jsx("span", { children: de }),
              /* @__PURE__ */ e.jsx("i", { className: `${I ? "fa-solid fa-check" : "fa-regular fa-copy"} text-[9px] opacity-60` })
            ]
          }
        ),
        /* @__PURE__ */ e.jsxs(Ie, { modal: !0, children: [
          /* @__PURE__ */ e.jsx(Fe, { asChild: !0, children: /* @__PURE__ */ e.jsxs(
            "button",
            {
              type: "button",
              disabled: !$,
              className: `flex items-center gap-[7px] h-[26px] px-2.5 rounded-[7px] border border-default text-[12px] font-semibold ${$ ? "cursor-pointer" : "cursor-default"} ${J.bg} ${J.fg}`,
              children: [
                /* @__PURE__ */ e.jsx("span", { className: "h-[7px] w-[7px] rounded-full bg-current animate-pulse" }),
                /* @__PURE__ */ e.jsx("span", { children: J.label }),
                $ && /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-chevron-down text-[8px] opacity-60" })
              ]
            }
          ) }),
          /* @__PURE__ */ e.jsx(Ae, { container: Q, children: /* @__PURE__ */ e.jsxs(ze, { sideOffset: 6, align: "start", className: `${da} w-[196px]`, children: [
            /* @__PURE__ */ e.jsx("div", { className: "px-[9px] pt-[5px] pb-[7px] text-[10px] font-bold uppercase tracking-[.08em] text-text-tertiary", children: "Durumu değiştir" }),
            P.map((B) => {
              const ce = (L == null ? void 0 : L.key) === B.key;
              return /* @__PURE__ */ e.jsx(pn, { children: /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  onClick: () => me(B),
                  className: `flex items-center gap-[9px] w-full px-[9px] py-[7px] rounded-[9px] text-[12.5px] font-semibold text-left cursor-pointer ${ce ? "bg-primary-subtle text-primary" : "text-text-primary hover:bg-surface-hover"}`,
                  children: [
                    /* @__PURE__ */ e.jsx("span", { className: `h-2 w-2 rounded-full ${B.dot}` }),
                    /* @__PURE__ */ e.jsx("span", { className: "flex-1", children: B.label }),
                    ce && /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-check text-[10px]" })
                  ]
                }
              ) }, B.key);
            })
          ] }) })
        ] }),
        m && /* @__PURE__ */ e.jsxs("span", { className: "flex items-center gap-1.5 h-[26px] px-2.5 rounded-[7px] border border-subtle bg-neutral-subtle text-text-secondary text-[11.5px] font-semibold", children: [
          /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-eye text-[10px]" }),
          "Takip ediliyor"
        ] }),
        !$ && /* @__PURE__ */ e.jsxs(
          "span",
          {
            title: "Bu görevi yalnız oluşturan, atanan kişi ya da ekip yöneticisi düzenleyebilir. Yorum yazabilirsiniz.",
            className: "flex items-center gap-1.5 h-[26px] px-2.5 rounded-[7px] border border-subtle bg-neutral-subtle text-text-secondary text-[11.5px] font-semibold",
            children: [
              /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-lock text-[10px]" }),
              "Salt okunur"
            ]
          }
        )
      ] }),
      /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-1.5 shrink-0", children: [
        /* @__PURE__ */ e.jsx("div", { className: "lt-860:hidden", children: /* @__PURE__ */ e.jsx(
          xn,
          {
            isPrivate: f ?? !!t.isPrivate,
            onChange: (B) => i("isPrivate", B),
            disabled: !$
          }
        ) }),
        /* @__PURE__ */ e.jsx("div", { className: "h-5 w-px bg-border-default mx-1" }),
        s === "modal" && /* @__PURE__ */ e.jsx(
          "button",
          {
            type: "button",
            onClick: o,
            title: r ? "Küçült" : "Tam ekran",
            className: `mobile:hidden flex items-center justify-center h-8 w-8 rounded-[9px] cursor-pointer ${r ? "bg-primary-subtle text-primary" : "text-text-tertiary hover:bg-surface-hover hover:text-text-primary"}`,
            children: /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${r ? "fa-compress" : "fa-expand"} text-[12px]` })
          }
        ),
        /* @__PURE__ */ e.jsxs(Ie, { modal: !0, open: q, onOpenChange: U, children: [
          /* @__PURE__ */ e.jsx(Fe, { asChild: !0, children: /* @__PURE__ */ e.jsx(
            "button",
            {
              type: "button",
              title: "Diğer seçenekler",
              className: `flex items-center justify-center h-8 w-8 rounded-[9px] cursor-pointer ${q ? "bg-surface-hover text-text-primary" : "text-text-tertiary hover:bg-surface-hover hover:text-text-primary"}`,
              children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-ellipsis text-sm" })
            }
          ) }),
          /* @__PURE__ */ e.jsx(Ae, { container: Q, children: /* @__PURE__ */ e.jsxs(
            ze,
            {
              sideOffset: 6,
              align: "end",
              collisionBoundary: Q ?? [],
              collisionPadding: 12,
              className: `${da} w-[244px]`,
              children: [
                X.map((B) => /* @__PURE__ */ e.jsxs(
                  "button",
                  {
                    type: "button",
                    onClick: B.onClick,
                    className: [
                      un,
                      B.danger ? "text-negative" : "text-text-secondary",
                      B.separator ? "border-t border-subtle mt-[5px]" : ""
                    ].join(" "),
                    children: [
                      /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${B.icon} text-[11px] w-[14px] opacity-75` }),
                      /* @__PURE__ */ e.jsx("span", { className: "flex-1", children: B.label }),
                      B.kbd && /* @__PURE__ */ e.jsx("span", { className: "font-mono text-[10px] text-text-tertiary", children: B.kbd })
                    ]
                  },
                  B.label
                )),
                /* @__PURE__ */ e.jsxs("div", { className: "mt-1.5 pt-[9px] px-[9px] pb-[7px] border-t border-subtle", children: [
                  /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2 mb-[7px]", children: [
                    /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-keyboard text-[11px] text-text-tertiary" }),
                    /* @__PURE__ */ e.jsx("span", { className: "text-[10px] font-extrabold uppercase tracking-[.09em] text-text-tertiary", children: "Kısayollar" })
                  ] }),
                  mn.map((B) => /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-2.5 py-1", children: [
                    /* @__PURE__ */ e.jsx("span", { className: "text-[11.5px] text-text-secondary", children: B.what }),
                    /* @__PURE__ */ e.jsx(fn, { children: B.key })
                  ] }, B.what))
                ] })
              ]
            }
          ) })
        ] }),
        s === "modal" && /* @__PURE__ */ e.jsx(
          "button",
          {
            type: "button",
            onClick: a,
            title: "Kapat (Esc)",
            className: "flex items-center justify-center h-8 w-8 ml-0.5 rounded-[9px] text-text-tertiary hover:bg-negative-subtle hover:text-negative cursor-pointer",
            children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-xmark text-sm" })
          }
        )
      ] })
    ] }),
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2 min-w-0 mt-1", children: [
      /* @__PURE__ */ e.jsx(
        "div",
        {
          ref: _,
          role: "textbox",
          "aria-label": xe("Tasks:Detail:TitleLabel", "Görev başlığı"),
          "aria-readonly": !$ || void 0,
          "aria-invalid": !!b || void 0,
          "aria-describedby": b ? G : void 0,
          contentEditable: $,
          suppressContentEditableWarning: !0,
          spellCheck: !1,
          onInput: $ ? (B) => i("title", B.currentTarget.textContent.trim()) : void 0,
          onBlur: $ ? (B) => i("title", B.currentTarget.textContent.trim()) : void 0,
          className: `flex-1 min-w-0 text-[22px] lt-560:text-[20px] font-extrabold tracking-[-.025em] leading-[1.2] text-text-primary px-2 -ml-2 py-[3px] rounded-[9px] border ${b ? "border-negative" : "border-transparent"} ${$ ? `cursor-text hover:bg-neutral-subtle focus:bg-neutral-subtle focus:shadow-focus focus:outline-none ${b ? "" : "hover:border-subtle focus:border-focus"}` : ""}`,
          children: u ?? t.title ?? "Başlıksız görev"
        }
      ),
      /* @__PURE__ */ e.jsx(
        "button",
        {
          type: "button",
          onClick: h,
          title: x ? "Favorilerden çıkar" : "Favorilere ekle",
          className: `flex items-center justify-center h-8 w-8 shrink-0 rounded-[9px] cursor-pointer ${x ? "bg-warning-subtle text-warning" : "text-text-tertiary hover:bg-surface-hover"}`,
          children: /* @__PURE__ */ e.jsx("i", { className: `fa-${x ? "solid" : "regular"} fa-star text-[15px]` })
        }
      )
    ] }),
    b && /* @__PURE__ */ e.jsx("p", { id: G, role: "alert", className: "mt-1 mb-0 text-[12px] font-semibold text-negative", children: b })
  ] });
}
const Tt = "z-popover rounded-[14px] border border-default bg-surface-elevated p-2 shadow-float animate-fade-in-fast", xa = "w-full h-[34px] pl-[31px] pr-3 rounded-[9px] border border-default bg-neutral-subtle text-text-primary text-[12.5px] focus:border-focus focus:bg-surface-base focus:shadow-focus focus:outline-none";
function Pe({ children: t }) {
  return /* @__PURE__ */ e.jsx(Mt, { asChild: !0, children: t });
}
function we({ label: t, children: s }) {
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-1 min-w-0", children: [
    /* @__PURE__ */ e.jsx("span", { className: "text-[10.5px] font-bold uppercase tracking-[.08em] text-text-tertiary select-none truncate", title: t, children: t }),
    s
  ] });
}
function ua({ name: t, size: s = 26 }) {
  return /* @__PURE__ */ e.jsx(
    "span",
    {
      className: "flex shrink-0 items-center justify-center rounded-full text-[color:var(--apya-avatar-fg)] font-bold",
      style: { height: s, width: s, background: tt(t), fontSize: s * 0.38 },
      children: et(t)
    }
  );
}
function ma(t) {
  if (t == null) return "—";
  const s = Math.max(0, Math.round(Number(t) * 60)), a = Math.floor(s / 60), r = s % 60;
  return a ? r ? `${a}s ${r}dk` : `${a}s` : `${r}dk`;
}
function bn({
  task: t = {},
  assigneeOptions: s = [],
  projectOptions: a = [],
  onFieldChange: r = () => {
  },
  statusValue: o,
  priorityValue: i,
  assigneeValue: n,
  projectValue: l,
  dueDateValue: d,
  startDateValue: u,
  tagsValue: b = [],
  progressPercent: f = 0,
  progressNote: x = "",
  onOpenTransfer: h,
  /* Düzenleme yetkisi yoksa ızgara salt okunur: tüm alanlar forma, oradan UpdateAsync'e
     gider; yetkisiz kullanıcı değiştirip Kaydet'te 403 alıyordu. */
  readOnly: m = !1,
  /* Doğrulama hataları (useTaskForm.errors): ilgili hücrenin altında gösterilir. */
  startDateError: j,
  dueDateError: y
}) {
  var te, oe;
  const N = p.useId(), c = p.useId(), [g, T] = p.useState(""), [$, M] = p.useState(""), [se, I] = p.useState(""), [O, R] = p.useState(!1), [z, q] = p.useState(null), U = o ?? t.status, _ = bt(i ?? t.priority), G = n ?? t.assigneeId ?? null, Q = l ?? t.projectId ?? null, Z = ((te = s.find((D) => D.value === G)) == null ? void 0 : te.label) || t.assigneeName || "Atanmamış", P = ((oe = a.find((D) => D.value === Q)) == null ? void 0 : oe.label) || t.projectName || "Projesiz", L = Pa(d ?? t.dueDate, void 0, U), J = s.filter(
    (D) => !g || D.label.toLowerCase().includes(g.toLowerCase())
  ), me = a.filter(
    (D) => !$ || D.label.toLowerCase().includes($.toLowerCase())
  ), de = () => {
    const D = se.trim();
    D && !b.includes(D) && r("tagNames", [...b, D]), I(""), R(!1);
  };
  return /* @__PURE__ */ e.jsx("div", { ref: q, className: "shrink-0 px-6 lt-860:px-4 py-3 border-b border-subtle bg-surface-base", children: /* @__PURE__ */ e.jsx(
    "fieldset",
    {
      disabled: m,
      className: "m-0 p-0 border-0 min-w-0 [&:disabled_label]:pointer-events-none [&_:disabled]:pointer-events-none [&:disabled_.fa-chevron-down]:hidden",
      children: /* @__PURE__ */ e.jsxs("div", { className: "grid grid-cols-[minmax(0,1.1fr)_minmax(142px,1.1fr)_minmax(142px,1.1fr)_minmax(0,1fr)_minmax(0,.7fr)_minmax(0,.9fr)_minmax(0,1.5fr)_minmax(0,1fr)] lt-1240:grid-cols-4 lt-860:grid-cols-2 lt-560:grid-cols-1 gap-y-3 gap-x-4", children: [
        /* @__PURE__ */ e.jsx(we, { label: "Sorumlu", children: /* @__PURE__ */ e.jsxs(Ie, { modal: !0, children: [
          /* @__PURE__ */ e.jsx(Fe, { asChild: !0, children: /* @__PURE__ */ e.jsxs(
            "button",
            {
              type: "button",
              className: "flex items-center gap-[9px] max-w-full px-[9px] -ml-[9px] py-[5px] rounded-[9px] border border-transparent hover:bg-neutral-subtle hover:border-subtle cursor-pointer",
              children: [
                /* @__PURE__ */ e.jsx(ua, { name: G ? Z : null }),
                /* @__PURE__ */ e.jsx("span", { className: "text-[13px] font-semibold text-text-primary truncate", children: Z }),
                /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-chevron-down text-[8px] text-text-tertiary" })
              ]
            }
          ) }),
          /* @__PURE__ */ e.jsx(Ae, { container: Re(z), children: /* @__PURE__ */ e.jsxs(ze, { sideOffset: 6, align: "start", className: `${Tt} w-[264px]`, children: [
            /* @__PURE__ */ e.jsxs("div", { className: "relative mb-[7px]", children: [
              /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-magnifying-glass absolute left-[11px] top-1/2 -translate-y-1/2 text-[11px] text-text-tertiary" }),
              /* @__PURE__ */ e.jsx(
                "input",
                {
                  autoFocus: !0,
                  type: "text",
                  value: g,
                  onChange: (D) => T(D.target.value),
                  placeholder: "Kişi ara…",
                  className: xa
                }
              )
            ] }),
            /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-0.5 max-h-[230px] overflow-y-auto custom-scrollbar", children: [
              /* @__PURE__ */ e.jsx(Pe, { children: /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  onClick: () => r("assigneeId", null),
                  className: `flex items-center gap-2.5 w-full px-2 py-[7px] rounded-[9px] text-[12.5px] text-left cursor-pointer ${G ? "text-text-primary hover:bg-surface-hover" : "bg-primary-subtle text-primary font-semibold"}`,
                  children: [
                    /* @__PURE__ */ e.jsx("span", { className: "flex h-6 w-6 items-center justify-center rounded-full bg-neutral-subtle text-text-tertiary", children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-user-slash text-[9px]" }) }),
                    /* @__PURE__ */ e.jsx("span", { children: "Atanmamış" })
                  ]
                }
              ) }),
              s.length === 0 && /* @__PURE__ */ e.jsx("div", { className: "px-2 py-1.5 text-[12px] text-text-tertiary", children: "Kullanıcı listesi yükleniyor…" }),
              J.map((D) => /* @__PURE__ */ e.jsx(Pe, { children: /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  onClick: () => r("assigneeId", D.value),
                  className: `flex items-center gap-2.5 w-full px-2 py-[7px] rounded-[9px] text-left cursor-pointer ${G === D.value ? "bg-primary-subtle" : "hover:bg-surface-hover"}`,
                  children: [
                    /* @__PURE__ */ e.jsx(ua, { name: D.label, size: 24 }),
                    /* @__PURE__ */ e.jsx("span", { className: "flex-1 text-[12.5px] font-semibold text-text-primary truncate", children: D.label }),
                    G === D.value && /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-check text-[10px] text-primary" })
                  ]
                }
              ) }, D.value))
            ] })
          ] }) })
        ] }) }),
        /* @__PURE__ */ e.jsxs(we, { label: "Son tarih", children: [
          /* @__PURE__ */ e.jsxs("label", { className: "flex items-center gap-[9px] px-[9px] -ml-[9px] py-[5px] rounded-[9px] border border-transparent hover:bg-neutral-subtle hover:border-subtle cursor-pointer", children: [
            /* @__PURE__ */ e.jsx("i", { className: `fa-regular fa-calendar text-[13px] ${L.tone}` }),
            /* @__PURE__ */ e.jsx(
              "input",
              {
                type: "date",
                value: (d ?? t.dueDate ?? "").slice(0, 10),
                onChange: (D) => r("dueDate", D.target.value),
                "aria-label": "Son tarih",
                "aria-invalid": !!y || void 0,
                "aria-describedby": y ? N : void 0,
                className: "bg-transparent border-0 p-0 text-text-primary text-[13px] font-semibold cursor-pointer focus:outline-none"
              }
            )
          ] }),
          y ? /* @__PURE__ */ e.jsx("span", { id: N, role: "alert", className: "-mt-0.5 text-[10.5px] font-semibold text-negative", children: y }) : L.hint && /* @__PURE__ */ e.jsx("span", { className: `-mt-0.5 text-[10.5px] font-semibold ${L.tone}`, children: L.hint })
        ] }),
        /* @__PURE__ */ e.jsxs(we, { label: "Başlangıç", children: [
          /* @__PURE__ */ e.jsxs("label", { className: "flex items-center gap-[9px] px-[9px] -ml-[9px] py-[5px] rounded-[9px] border border-transparent hover:bg-neutral-subtle hover:border-subtle cursor-pointer", children: [
            /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-calendar text-[13px] text-text-tertiary" }),
            /* @__PURE__ */ e.jsx(
              "input",
              {
                type: "date",
                value: (u ?? t.startDate ?? "").slice(0, 10),
                onChange: (D) => r("startDate", D.target.value),
                "aria-label": "Başlangıç",
                "aria-invalid": !!j || void 0,
                "aria-describedby": j ? c : void 0,
                className: "bg-transparent border-0 p-0 text-text-primary text-[13px] font-semibold cursor-pointer focus:outline-none"
              }
            )
          ] }),
          j && /* @__PURE__ */ e.jsx("span", { id: c, role: "alert", className: "-mt-0.5 text-[10.5px] font-semibold text-negative", children: j })
        ] }),
        /* @__PURE__ */ e.jsx(we, { label: "İlerleme", children: /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-1.5 pt-[5px]", children: [
          /* @__PURE__ */ e.jsxs("div", { className: "flex items-baseline justify-between", children: [
            /* @__PURE__ */ e.jsxs("span", { className: "font-mono text-[15px] font-extrabold tracking-[-.02em] text-text-primary", children: [
              "%",
              f
            ] }),
            /* @__PURE__ */ e.jsx("span", { className: "text-[11px] font-medium text-text-tertiary truncate", children: x })
          ] }),
          /* @__PURE__ */ e.jsx("div", { className: "h-1.5 rounded-full bg-neutral-subtle overflow-hidden", children: /* @__PURE__ */ e.jsx(
            "div",
            {
              className: "h-full rounded-full bg-primary transition-[width] duration-300 ease-[cubic-bezier(.16,1,.3,1)]",
              style: { width: `${f}%` }
            }
          ) })
        ] }) }),
        /* @__PURE__ */ e.jsx(we, { label: "Öncelik", children: /* @__PURE__ */ e.jsx("div", { className: "flex items-center h-8", children: /* @__PURE__ */ e.jsxs(Ie, { modal: !0, children: [
          /* @__PURE__ */ e.jsx(Fe, { asChild: !0, children: /* @__PURE__ */ e.jsxs(
            "button",
            {
              type: "button",
              className: `flex items-center gap-[7px] h-[26px] px-2.5 rounded-[7px] text-[12.5px] font-bold cursor-pointer ${_.bg} ${_.fg}`,
              children: [
                /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${_.icon} text-[11px]` }),
                /* @__PURE__ */ e.jsx("span", { children: _.label }),
                /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-chevron-down text-[8px] opacity-60" })
              ]
            }
          ) }),
          /* @__PURE__ */ e.jsx(Ae, { container: Re(z), children: /* @__PURE__ */ e.jsxs(ze, { sideOffset: 6, align: "start", className: `${Tt} w-[184px]`, children: [
            /* @__PURE__ */ e.jsx("div", { className: "px-[9px] pt-[5px] pb-[7px] text-[10px] font-bold uppercase tracking-[.08em] text-text-tertiary", children: "Öncelik seç" }),
            Cs.map((D) => {
              const X = Ts[D], B = (i ?? t.priority) === D;
              return /* @__PURE__ */ e.jsx(Pe, { children: /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  onClick: () => r("priority", D),
                  className: `flex items-center gap-[9px] w-full px-[9px] py-[7px] rounded-[9px] text-[12.5px] font-semibold text-left cursor-pointer ${B ? "bg-primary-subtle text-primary" : "text-text-primary hover:bg-surface-hover"}`,
                  children: [
                    /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${X.icon} text-[11px] w-[13px]` }),
                    /* @__PURE__ */ e.jsx("span", { className: "flex-1", children: X.label }),
                    B && /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-check text-[10px]" })
                  ]
                }
              ) }, D);
            })
          ] }) })
        ] }) }) }),
        /* @__PURE__ */ e.jsx(we, { label: "Etiketler", children: /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-1.5 flex-wrap min-h-8", children: [
          b.map((D) => /* @__PURE__ */ e.jsxs(
            "span",
            {
              className: "inline-flex items-center gap-1.5 h-6 px-2 rounded-[7px] border border-primary bg-primary-subtle text-primary text-[11.5px] font-bold",
              children: [
                /* @__PURE__ */ e.jsx("span", { children: D }),
                !m && /* @__PURE__ */ e.jsx(
                  "button",
                  {
                    type: "button",
                    "aria-label": "Etiketi kaldır",
                    onClick: () => r("tagNames", b.filter((X) => X !== D)),
                    className: "flex items-center p-0 border-0 bg-transparent text-current opacity-55 hover:opacity-100 hover:text-negative cursor-pointer",
                    children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-xmark text-[9px]" })
                  }
                )
              ]
            },
            D
          )),
          m ? b.length === 0 && /* @__PURE__ */ e.jsx("span", { className: "text-[12px] text-text-tertiary", children: "—" }) : O ? /* @__PURE__ */ e.jsx(
            "input",
            {
              autoFocus: !0,
              type: "text",
              value: se,
              onChange: (D) => I(D.target.value),
              onBlur: de,
              onKeyDown: (D) => {
                D.key === "Enter" && de(), D.key === "Escape" && (I(""), R(!1));
              },
              placeholder: "Etiket…",
              className: "h-6 w-24 px-2 rounded-[7px] border border-focus bg-surface-base text-text-primary text-[11.5px] shadow-focus focus:outline-none"
            }
          ) : /* @__PURE__ */ e.jsxs(
            "button",
            {
              type: "button",
              "aria-label": "Yeni etiket ekle",
              onClick: () => R(!0),
              className: "flex items-center gap-1.5 h-6 px-[9px] rounded-[7px] border border-dashed border-strong bg-transparent text-text-tertiary text-[11.5px] font-semibold hover:border-focus hover:text-primary hover:bg-primary-subtle cursor-pointer",
              children: [
                /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-plus text-[9px]" }),
                "Etiket"
              ]
            }
          )
        ] }) }),
        /* @__PURE__ */ e.jsx(we, { label: "Proje", children: /* @__PURE__ */ e.jsxs(Ie, { modal: !0, children: [
          /* @__PURE__ */ e.jsx(Fe, { asChild: !0, children: /* @__PURE__ */ e.jsxs(
            "button",
            {
              type: "button",
              className: "flex items-center gap-[9px] max-w-full px-[9px] -ml-[9px] py-[5px] rounded-[9px] border border-transparent hover:bg-neutral-subtle hover:border-subtle cursor-pointer",
              children: [
                /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-folder-open text-[13px] text-text-tertiary" }),
                /* @__PURE__ */ e.jsx("span", { className: "text-[13px] font-semibold text-text-primary truncate", children: P }),
                /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-chevron-down text-[8px] text-text-tertiary" })
              ]
            }
          ) }),
          /* @__PURE__ */ e.jsx(Ae, { container: Re(z), children: /* @__PURE__ */ e.jsxs(ze, { sideOffset: 6, align: "start", className: `${Tt} w-[250px]`, children: [
            /* @__PURE__ */ e.jsxs("div", { className: "relative mb-[7px]", children: [
              /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-magnifying-glass absolute left-[11px] top-1/2 -translate-y-1/2 text-[11px] text-text-tertiary" }),
              /* @__PURE__ */ e.jsx(
                "input",
                {
                  autoFocus: !0,
                  type: "text",
                  value: $,
                  onChange: (D) => M(D.target.value),
                  placeholder: "Proje ara…",
                  className: xa
                }
              )
            ] }),
            /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-0.5 max-h-[210px] overflow-y-auto custom-scrollbar", children: [
              /* @__PURE__ */ e.jsx(Pe, { children: /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  onClick: () => r("projectId", null),
                  className: `flex items-center gap-2.5 w-full px-2 py-[7px] rounded-[9px] text-[12.5px] font-semibold text-left cursor-pointer ${Q ? "text-text-primary hover:bg-surface-hover" : "bg-primary-subtle text-primary"}`,
                  children: [
                    /* @__PURE__ */ e.jsx("span", { className: "h-[9px] w-[9px] shrink-0 rounded-[3px] bg-neutral-400" }),
                    /* @__PURE__ */ e.jsx("span", { className: "flex-1", children: "Projesiz" })
                  ]
                }
              ) }),
              me.map((D) => /* @__PURE__ */ e.jsx(Pe, { children: /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  onClick: () => r("projectId", D.value),
                  className: `flex items-center gap-2.5 w-full px-2 py-[7px] rounded-[9px] text-[12.5px] font-semibold text-left cursor-pointer ${Q === D.value ? "bg-primary-subtle text-primary" : "text-text-primary hover:bg-surface-hover"}`,
                  children: [
                    /* @__PURE__ */ e.jsx("span", { className: "h-[9px] w-[9px] shrink-0 rounded-[3px] bg-primary" }),
                    /* @__PURE__ */ e.jsx("span", { className: "flex-1 truncate", children: D.label }),
                    Q === D.value && /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-check text-[10px] text-primary" })
                  ]
                }
              ) }, D.value))
            ] }),
            /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-0.5 mt-[7px] pt-[7px] border-t border-subtle", children: [
              /* @__PURE__ */ e.jsx(Pe, { children: /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  onClick: () => h == null ? void 0 : h("move"),
                  className: "flex items-center gap-2.5 w-full px-2 py-[7px] rounded-[9px] text-[12.5px] font-semibold text-left text-text-secondary hover:bg-surface-hover hover:text-primary cursor-pointer",
                  children: [
                    /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-right-left text-[11px] w-[14px] opacity-70" }),
                    /* @__PURE__ */ e.jsx("span", { className: "flex-1", children: "Başka projeye taşı…" })
                  ]
                }
              ) }),
              /* @__PURE__ */ e.jsx(Pe, { children: /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  onClick: () => h == null ? void 0 : h("copy"),
                  className: "flex items-center gap-2.5 w-full px-2 py-[7px] rounded-[9px] text-[12.5px] font-semibold text-left text-text-secondary hover:bg-surface-hover hover:text-primary cursor-pointer",
                  children: [
                    /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-clone text-[11px] w-[14px] opacity-70" }),
                    /* @__PURE__ */ e.jsx("span", { className: "flex-1", children: "Başka projeye kopyala…" })
                  ]
                }
              ) })
            ] })
          ] }) })
        ] }) }),
        /* @__PURE__ */ e.jsx(we, { label: "Harcanan / tahmin", children: /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-[9px] h-8", children: [
          /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-clock text-[13px] text-text-tertiary" }),
          /* @__PURE__ */ e.jsx("span", { className: "font-mono text-[13px] font-bold text-text-primary", children: ma(t.spentHours ?? 0) }),
          /* @__PURE__ */ e.jsxs("span", { className: "text-[12px] text-text-tertiary", children: [
            "/ ",
            t.estimatedHours != null ? ma(t.estimatedHours) : "—"
          ] })
        ] }) })
      ] })
    }
  ) });
}
const yn = "z-popover w-[225px] rounded-[13px] border border-default bg-surface-elevated p-1.5 shadow-float animate-fade-in-fast max-h-[var(--radix-popover-content-available-height)] overflow-y-auto";
function _t({ entries: t = [], onPick: s, children: a }) {
  const [r, o] = p.useState(null), i = Re(r);
  return /* @__PURE__ */ e.jsx("span", { ref: o, className: "contents", children: /* @__PURE__ */ e.jsxs(Ie, { modal: !0, children: [
    /* @__PURE__ */ e.jsx(Fe, { asChild: !0, children: a }),
    /* @__PURE__ */ e.jsx(Ae, { container: i, children: /* @__PURE__ */ e.jsxs(ze, { sideOffset: 6, align: "start", collisionPadding: 12, className: yn, children: [
      /* @__PURE__ */ e.jsx("div", { className: "px-[9px] pt-[5px] pb-[7px] text-[10px] font-bold uppercase tracking-[.08em] text-text-tertiary", children: "Özellik ekle" }),
      t.map((n) => /* @__PURE__ */ e.jsx(Mt, { asChild: !0, children: /* @__PURE__ */ e.jsxs(
        "button",
        {
          type: "button",
          onClick: () => s == null ? void 0 : s(n.code, n.isAssigned),
          className: [
            "flex items-center gap-[9px] w-full px-[9px] py-[7px] rounded-[9px]",
            "text-[12.5px] font-semibold text-left cursor-pointer",
            n.isAssigned ? "text-text-tertiary hover:bg-surface-hover" : "text-text-primary hover:bg-surface-hover"
          ].join(" "),
          children: [
            /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${n.icon} text-[12px] w-[15px] opacity-85`, "aria-hidden": "true" }),
            /* @__PURE__ */ e.jsx("span", { className: "flex-1 truncate", children: n.title }),
            n.isAssigned && /* @__PURE__ */ e.jsx("span", { className: "shrink-0 text-[10px] font-extrabold text-primary", children: "✓ açık" })
          ]
        }
      ) }, n.code)),
      t.length === 0 && /* @__PURE__ */ e.jsx("div", { className: "px-[9px] py-[7px] text-[11.5px] text-text-tertiary", children: "Eklenecek başka özellik yok." })
    ] }) })
  ] }) });
}
function gn({
  activeTab: t,
  onTabChange: s,
  orderedTabs: a = [],
  draggingCode: r,
  onDragStart: o,
  onDragEnd: i,
  onReorderTo: n,
  onReorderDrop: l,
  pickerEntries: d = [],
  onPickFeature: u,
  counts: b = {},
  isDirty: f = !1,
  canAdd: x = !0
}) {
  const [h, m] = p.useState(!1);
  return /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5 px-6 border-b border-subtle bg-surface-base", children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-1 py-2.5 flex-1 min-w-0 overflow-x-auto custom-scrollbar", children: [
      a.map((j) => {
        const y = t === j.code, N = b[j.code] || 0;
        return /* @__PURE__ */ e.jsxs(
          "button",
          {
            type: "button",
            draggable: !0,
            title: "Sürükleyerek sırayı değiştirin",
            ...Ba(() => s(j.code)),
            onDragStart: (c) => {
              o(j.code);
              try {
                c.dataTransfer.effectAllowed = "move", c.dataTransfer.setData("text/plain", j.code);
              } catch {
              }
            },
            onDragOver: (c) => {
              c.preventDefault(), n(j.code);
            },
            onDrop: (c) => {
              c.preventDefault(), l == null || l();
            },
            onDragEnd: i,
            className: [
              "flex shrink-0 items-center gap-2 h-[34px] px-[13px] rounded-[10px]",
              "text-[12.5px] whitespace-nowrap cursor-grab active:cursor-grabbing",
              "transition-opacity duration-fast",
              y ? "bg-primary-subtle text-primary font-bold" : "text-text-secondary font-medium hover:bg-surface-hover",
              r === j.code ? "opacity-35" : "opacity-100"
            ].join(" "),
            children: [
              /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${j.icon} text-[11px] opacity-85` }),
              /* @__PURE__ */ e.jsx("span", { children: j.title }),
              N > 0 && /* @__PURE__ */ e.jsx("span", { className: [
                "flex items-center justify-center h-[17px] min-w-[17px] px-[5px]",
                "rounded-full text-[10px] font-extrabold",
                y ? "bg-primary text-white" : "bg-neutral-subtle text-text-tertiary"
              ].join(" "), children: N })
            ]
          },
          j.code
        );
      }),
      x && /* @__PURE__ */ e.jsx(_t, { entries: d, onPick: u, children: /* @__PURE__ */ e.jsxs(
        "button",
        {
          type: "button",
          title: "Özellik ekle",
          onClick: () => m(!1),
          onMouseEnter: () => m(!0),
          onMouseLeave: () => m(!1),
          className: [
            "flex shrink-0 items-center gap-[7px] h-[34px] ml-1 rounded-[10px]",
            "border border-dashed border-primary bg-primary-subtle text-primary",
            "text-[12.5px] font-bold whitespace-nowrap cursor-pointer",
            "hover:border-solid",
            "transition-[padding] duration-[160ms] ease-[cubic-bezier(.16,1,.3,1)]",
            h ? "px-[13px]" : "px-[11px]"
          ].join(" "),
          children: [
            /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-plus text-[11px]" }),
            h && /* @__PURE__ */ e.jsx("span", { className: "animate-fade-in-fast", children: "Özellik ekle" })
          ]
        }
      ) })
    ] }),
    f && /* @__PURE__ */ e.jsxs("span", { className: "flex shrink-0 items-center gap-[7px] h-[26px] px-2.5 rounded-full bg-warning-subtle text-warning text-[11px] font-bold", children: [
      /* @__PURE__ */ e.jsx("span", { className: "h-[7px] w-[7px] rounded-full bg-warning animate-pulse" }),
      "Taslak"
    ] })
  ] });
}
function vn({
  activeTab: t,
  onTabChange: s,
  orderedTabs: a = [],
  draggingCode: r,
  onDragStart: o,
  onDragEnd: i,
  onReorderTo: n,
  onReorderDrop: l,
  pickerEntries: d = [],
  onPickFeature: u,
  counts: b = {},
  canAdd: f = !0
}) {
  return /* @__PURE__ */ e.jsxs(
    "nav",
    {
      "aria-label": "Görev özellikleri",
      className: "flex lt-860:hidden flex-col gap-[3px] w-[238px] shrink-0 py-4 px-3 border-r border-subtle bg-surface-base overflow-y-auto custom-scrollbar",
      children: [
        /* @__PURE__ */ e.jsx("span", { className: "px-2.5 pt-1 pb-2 text-[10px] font-extrabold uppercase tracking-[.1em] text-text-tertiary", children: "Özellikler" }),
        a.map((x) => {
          const h = t === x.code, m = b[x.code] || 0;
          return /* @__PURE__ */ e.jsxs(
            "button",
            {
              type: "button",
              draggable: !0,
              title: "Sürükleyerek sırayı değiştirin",
              ...Ba(() => s(x.code)),
              onDragStart: (j) => {
                o(x.code);
                try {
                  j.dataTransfer.effectAllowed = "move", j.dataTransfer.setData("text/plain", x.code);
                } catch {
                }
              },
              onDragOver: (j) => {
                j.preventDefault(), n(x.code);
              },
              onDrop: (j) => {
                j.preventDefault(), l == null || l();
              },
              onDragEnd: i,
              className: [
                "flex shrink-0 items-center gap-[11px] h-9 px-[11px] rounded-[9px]",
                "text-[12.5px] text-left cursor-grab active:cursor-grabbing",
                "transition-opacity duration-fast",
                h ? "bg-primary-subtle text-primary font-bold" : "text-text-secondary font-medium hover:bg-surface-hover",
                r === x.code ? "opacity-35" : "opacity-100"
              ].join(" "),
              children: [
                /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${x.icon} text-[12px] w-[15px] opacity-85` }),
                /* @__PURE__ */ e.jsx("span", { className: "flex-1 truncate", children: x.title }),
                m > 0 && /* @__PURE__ */ e.jsx("span", { className: [
                  "flex items-center justify-center h-[17px] min-w-[17px] px-[5px]",
                  "rounded-full text-[10px] font-extrabold",
                  h ? "bg-primary text-white" : "bg-neutral-subtle text-text-tertiary"
                ].join(" "), children: m })
              ]
            },
            x.code
          );
        }),
        f && /* @__PURE__ */ e.jsx(_t, { entries: d, onPick: u, children: /* @__PURE__ */ e.jsxs(
          "button",
          {
            type: "button",
            className: "flex shrink-0 items-center gap-[11px] h-9 mt-1.5 px-[11px] rounded-[9px] border border-dashed border-primary bg-primary-subtle text-primary text-[12.5px] font-bold text-left cursor-pointer hover:border-solid",
            children: [
              /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-plus text-[11px] w-[15px]" }),
              /* @__PURE__ */ e.jsx("span", { children: "Özellik ekle" })
            ]
          }
        ) })
      ]
    }
  );
}
function Ee({ label: t, value: s, avatarName: a }) {
  return /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-3 py-[9px] border-t border-subtle", children: [
    /* @__PURE__ */ e.jsx("span", { className: "text-[12.5px] text-text-tertiary shrink-0", children: t }),
    /* @__PURE__ */ e.jsxs("span", { className: "flex items-center gap-[7px] min-w-0", children: [
      a && /* @__PURE__ */ e.jsx(
        "span",
        {
          className: "flex shrink-0 items-center justify-center h-[21px] w-[21px] rounded-full text-[color:var(--apya-avatar-fg)] text-[8.5px] font-bold",
          style: { background: tt(a) },
          children: et(a)
        }
      ),
      /* @__PURE__ */ e.jsx("span", { className: "text-[12.5px] font-semibold text-text-primary truncate", title: typeof s == "string" ? s : void 0, children: s || "—" })
    ] })
  ] });
}
const ot = (t) => t ? new Intl.DateTimeFormat("tr-TR", {
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
  hour: "2-digit",
  minute: "2-digit"
}).format(new Date(t)) : "—";
function pa({ task: t = {}, nameById: s, compact: a = !1 }) {
  const r = (n, l) => {
    var d;
    return n || l && ((d = s == null ? void 0 : s.get) == null ? void 0 : d.call(s, l)) || null;
  }, o = r(t.creatorName, t.creatorId), i = t.lastModificationTime ? r(t.lastModifierName, t.lastModifierId) : null;
  if (a) {
    const n = [
      ["Oluşturan", `${o || "Bilinmiyor"} · ${ot(t.creationTime)}`],
      i && ["Güncelleyen", `${i} · ${ot(t.lastModificationTime)}`],
      t.taskType && ["Görev tipi", t.taskType],
      t.sprint && ["Sprint", t.sprint],
      ["İzleyenler", (t.watcherNames || []).join(", ") || "Kimse izlemiyor"]
    ].filter(Boolean);
    return /* @__PURE__ */ e.jsx("dl", { "aria-label": "Kayıt bilgisi", className: "m-0 flex flex-wrap gap-x-5 gap-y-1.5 px-1 text-[12px]", children: n.map(([l, d]) => /* @__PURE__ */ e.jsxs("div", { className: "flex items-baseline gap-1.5 min-w-0", children: [
      /* @__PURE__ */ e.jsx("dt", { className: "text-text-tertiary", children: l }),
      /* @__PURE__ */ e.jsx("dd", { className: "m-0 font-semibold text-text-secondary truncate", title: d, children: d })
    ] }, l)) });
  }
  return /* @__PURE__ */ e.jsx("aside", { className: "flex flex-col gap-3.5 min-w-0", children: /* @__PURE__ */ e.jsxs("div", { className: "rounded-2xl border border-subtle bg-surface-base p-[18px] shadow-xs", children: [
    /* @__PURE__ */ e.jsx("h3", { className: "mt-0 mb-1.5 text-[13.5px] font-bold text-text-primary", children: "Detaylar" }),
    /* @__PURE__ */ e.jsx(Ee, { label: "Oluşturan", value: o || "Bilinmiyor", avatarName: o }),
    /* @__PURE__ */ e.jsx(Ee, { label: "Oluşturma tarihi", value: ot(t.creationTime) }),
    /* @__PURE__ */ e.jsx(Ee, { label: "Güncelleyen", value: i || "—", avatarName: i }),
    /* @__PURE__ */ e.jsx(Ee, { label: "Son güncelleme", value: ot(t.lastModificationTime) }),
    /* @__PURE__ */ e.jsx(Ee, { label: "Görev tipi", value: t.taskType }),
    /* @__PURE__ */ e.jsx(Ee, { label: "Sprint", value: t.sprint }),
    /* @__PURE__ */ e.jsx(Ee, { label: "İzleyenler", value: (t.watcherNames || []).join(", ") || "Kimse izlemiyor" })
  ] }) });
}
const fa = "flex flex-col rounded-2xl border border-subtle bg-surface-base p-[18px] shadow-xs";
function Dt({ name: t, size: s = 32 }) {
  return /* @__PURE__ */ e.jsx(
    "span",
    {
      className: "flex shrink-0 items-center justify-center rounded-full text-[color:var(--apya-avatar-fg)] font-bold",
      style: { height: s, width: s, background: tt(t), fontSize: s * 0.34 },
      children: et(t)
    }
  );
}
function ha({ open: t, onClick: s, label: a }) {
  return /* @__PURE__ */ e.jsx(
    "button",
    {
      type: "button",
      onClick: s,
      "aria-expanded": t,
      "aria-label": `${a} — ${t ? "daralt" : "genişlet"}`,
      title: t ? "Daralt" : "Genişlet",
      className: "flex items-center justify-center h-7 w-7 rounded-lg text-text-tertiary hover:bg-surface-hover hover:text-text-primary cursor-pointer",
      children: /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${t ? "fa-chevron-up" : "fa-chevron-down"} text-[12px]` })
    }
  );
}
const Qe = (t) => [t == null ? void 0 : t.name, t == null ? void 0 : t.surname].filter(Boolean).join(" ") || (t == null ? void 0 : t.userName) || "", ht = "📎 ";
function jn({ text: t, attachments: s }) {
  const a = String(t ?? "").split(`
`);
  return /* @__PURE__ */ e.jsx("p", { className: "m-0 text-[13px] leading-[1.65] text-text-secondary whitespace-pre-wrap", children: a.map((r, o) => {
    const i = r.startsWith(ht) ? r.slice(ht.length).trim() : null, n = i ? s.find((l) => l.fileName === i) : null;
    return /* @__PURE__ */ e.jsxs(Me.Fragment, { children: [
      o > 0 && `
`,
      n ? (
        /* Bağlantı belirteci (text-text-link): koyu temada text-primary 4,3:1 kalıyordu (AA 4,5). */
        /* @__PURE__ */ e.jsxs(
          "a",
          {
            href: n.downloadUrl,
            target: "_blank",
            rel: "noopener noreferrer",
            className: "inline-flex items-center gap-1 font-semibold text-text-link hover:underline",
            children: [
              /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-paperclip text-[11px]", "aria-hidden": "true" }),
              i
            ]
          }
        )
      ) : r
    ] }, o);
  }) });
}
const ba = (t) => t ? new Intl.DateTimeFormat("tr-TR", {
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
  hour: "2-digit",
  minute: "2-digit"
}).format(new Date(t)) : "";
function Nn({
  task: t = {},
  onFieldChange: s = () => {
  },
  descriptionValue: a,
  checklist: r,
  currentUserName: o = "Ben",
  /* Düzenleme yetkisi yoksa açıklama ve kontrol listesi salt okunur. Yorumlar açık
     kalır: görevi görebilen herkes yorum yazabilir (ürün kararı, 2026-09-28). */
  readOnly: i = !1,
  /* Açıklama | Yorumlar iki sütun düzeni (çağıran genişliğe göre karar verir). */
  twoColumn: n = !1,
  /* Sol sütunun altına basılan ek içerik (kayıt bilgisi şeridi). */
  details: l = null
}) {
  const d = t == null ? void 0 : t.id, u = ie(), [b, f] = p.useState(!0), [x, h] = p.useState(""), m = (r == null ? void 0 : r.items) ?? [], j = m.filter((v) => v.isDone).length, y = m.length ? Math.round(j / m.length * 100) : 0, N = async () => {
    const v = x.trim();
    if (!(!v || !d)) {
      h("");
      try {
        await r.addItem(v);
      } catch (k) {
        h((E) => E || v), F(k, "Madde eklenemedi.");
      }
    }
  }, [c, g] = p.useState(!0), [T, $] = p.useState(""), [M, se] = p.useState(!1), [I, O] = p.useState(!1), [R, z] = p.useState(null), [q, U] = p.useState(""), [_, G] = p.useState([]), [Q, Z] = p.useState(!1), [P, L] = p.useState(""), { data: J, isFetched: me } = H({
    queryKey: ["task-users-lookup"],
    queryFn: () => {
      var v, k, E, K;
      return Promise.resolve((K = (E = (k = (v = window == null ? void 0 : window.apya) == null ? void 0 : v.platform) == null ? void 0 : k.tasks) == null ? void 0 : E.task) == null ? void 0 : K.getUsersLookup()).then((ee) => (ee == null ? void 0 : ee.items) ?? []);
    },
    enabled: Q,
    staleTime: 6e4,
    meta: { persist: !1 }
  }), de = P.trim().toLocaleLowerCase("tr-TR"), te = (J ?? []).filter((v) => !de || `${Qe(v)} ${v.userName ?? ""}`.toLocaleLowerCase("tr-TR").includes(de)), oe = (v) => {
    const k = Qe(v);
    $((E) => `${E && !/\s$/.test(E) ? `${E} ` : E}@${k} `), G((E) => E.some((K) => K.id === v.id) ? E : [...E, { id: v.id, label: k }]), Z(!1), L("");
  }, { data: D = [] } = H({
    queryKey: ["task-comments", d],
    queryFn: () => {
      var v, k, E, K;
      return Promise.resolve((K = (E = (k = (v = window == null ? void 0 : window.apya) == null ? void 0 : v.platform) == null ? void 0 : k.tasks) == null ? void 0 : E.task) == null ? void 0 : K.getComments(d));
    },
    enabled: !!d,
    staleTime: 1e4,
    meta: { persist: !1 }
  }), X = gt(d, {
    enabled: D.some((v) => String(v.text ?? "").includes(ht))
  }), B = async (v) => {
    if (v)
      try {
        await X.upload(v), $((k) => (k && !k.endsWith(`
`) ? k + `
` : k) + ht + v.name);
      } catch (k) {
        F(k, "Dosya eklenemedi.");
      }
  }, ce = async () => {
    await u.invalidateQueries({ queryKey: ["task-comments", d] }), await u.invalidateQueries({ queryKey: ["task-detail", d] });
  }, C = async () => {
    const v = T.trim();
    if (!(!v || !d || I)) {
      O(!0);
      try {
        const k = _.filter((E) => v.includes(`@${E.label}`)).map((E) => E.id);
        await Promise.resolve(window.apya.platform.tasks.task.addComment(d, v, k)), await ce(), $(""), G([]);
      } catch (k) {
        F(k, "Yorum gönderilemedi.");
      } finally {
        O(!1);
      }
    }
  }, Y = async (v) => {
    const k = q.trim();
    if (!(!k || !d))
      try {
        let E = [];
        k.includes("@") && (E = (await u.fetchQuery({
          queryKey: ["task-users-lookup"],
          queryFn: () => {
            var ee, ve, st, Ye;
            return Promise.resolve((Ye = (st = (ve = (ee = window == null ? void 0 : window.apya) == null ? void 0 : ee.platform) == null ? void 0 : ve.tasks) == null ? void 0 : st.task) == null ? void 0 : Ye.getUsersLookup()).then((Le) => (Le == null ? void 0 : Le.items) ?? []);
          },
          staleTime: 6e4
        }) ?? []).filter((ee) => {
          const ve = Qe(ee);
          return ve && k.includes(`@${ve}`);
        }).map((ee) => ee.id)), await Promise.resolve(window.apya.platform.tasks.task.replyToComment(v, k, E)), await ce(), U(""), z(null);
      } catch (E) {
        F(E, "Yanıt gönderilemedi.");
      }
  }, V = !!T.trim() && !I;
  return (
    /* twoColumn (2026-12-06): solda Açıklama + kontrol listesi + kayıt bilgisi, sağda
       Yorumlar — 15" ekranda yorumlar kaydırmadan görünsün. Her sütun kendi içinde
       kayar. Dar alanda (twoColumn=false) eski tek akış: `contents` sarmalayıcıları
       düzene katılmaz. */
    /* @__PURE__ */ e.jsxs(
      "div",
      {
        className: n ? "grid h-full min-h-0 grid-cols-[minmax(0,1.5fr)_minmax(300px,1fr)] gap-5" : "flex flex-col gap-4 min-w-0",
        children: [
          /* @__PURE__ */ e.jsxs("div", { className: n ? "flex flex-col gap-4 min-w-0 min-h-0 overflow-y-auto custom-scrollbar pr-1" : "contents", children: [
            /* @__PURE__ */ e.jsxs("section", { className: "flex flex-col gap-[9px]", children: [
              /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between", children: [
                /* @__PURE__ */ e.jsx("h2", { className: "text-[13.5px] font-bold text-text-primary", children: "Açıklama" }),
                /* @__PURE__ */ e.jsx("span", { className: "text-[11px] text-text-tertiary", children: "Zengin metin · WYSIWYG" })
              ] }),
              /* @__PURE__ */ e.jsx(
                Ea,
                {
                  value: a ?? t.description ?? "",
                  onChange: (v) => s("description", v),
                  readOnly: i
                },
                d
              )
            ] }),
            m.length === 0 ? !i && /* @__PURE__ */ e.jsxs("label", { className: "flex items-center gap-2.5 h-9 px-3 rounded-[10px] border border-dashed border-strong bg-surface-base focus-within:border-solid focus-within:border-focus focus-within:shadow-focus", children: [
              /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-square-check text-[13px] text-text-tertiary", "aria-hidden": "true" }),
              /* @__PURE__ */ e.jsx("span", { className: "shrink-0 text-[12.5px] font-bold text-text-secondary", children: "Kontrol listesi" }),
              /* @__PURE__ */ e.jsx(
                "input",
                {
                  type: "text",
                  value: x,
                  onChange: (v) => h(v.target.value),
                  onKeyDown: (v) => {
                    v.key === "Enter" && N();
                  },
                  placeholder: "Yeni madde yaz ve Enter'a bas…",
                  className: "flex-1 min-w-0 h-full border-0 bg-transparent text-text-primary text-[12.5px] focus:outline-none"
                }
              )
            ] }) : /* @__PURE__ */ e.jsxs("section", { className: fa, children: [
              /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-3", children: [
                /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5", children: [
                  /* @__PURE__ */ e.jsx("h2", { className: "text-[13.5px] font-bold text-text-primary", children: "Kontrol listesi" }),
                  /* @__PURE__ */ e.jsxs("span", { className: "flex items-center h-5 px-2 rounded-full bg-neutral-subtle text-text-secondary font-mono text-[11px] font-bold", children: [
                    j,
                    "/",
                    m.length
                  ] })
                ] }),
                /* @__PURE__ */ e.jsx(ha, { label: "Kontrol listesi", open: b, onClick: () => f((v) => !v) })
              ] }),
              b && /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-1 mt-3.5", children: [
                /* @__PURE__ */ e.jsx("div", { className: "h-1.5 mb-2 rounded-full bg-neutral-subtle overflow-hidden", children: /* @__PURE__ */ e.jsx(
                  "div",
                  {
                    className: "h-full rounded-full bg-success transition-[width] duration-300 ease-[cubic-bezier(.16,1,.3,1)]",
                    style: { width: `${y}%` }
                  }
                ) }),
                m.map((v) => /* @__PURE__ */ e.jsxs("div", { className: "group flex items-center gap-[11px] px-2 py-[7px] rounded-[9px] hover:bg-surface-raised", children: [
                  /* @__PURE__ */ e.jsx(
                    "button",
                    {
                      type: "button",
                      disabled: i,
                      "aria-label": v.isDone ? "Tamamlandı işaretini kaldır" : "Tamamlandı işaretle",
                      onClick: () => r.toggleItem(v.id).catch((k) => F(k, "Durum güncellenemedi.")),
                      className: `flex shrink-0 items-center justify-center h-[18px] w-[18px] p-0 rounded-[5px] border-[1.5px] text-white ${i ? "cursor-default" : "cursor-pointer"} transition-colors duration-fast ${v.isDone ? "bg-success border-success" : "bg-transparent border-strong"}`,
                      children: v.isDone && /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-check text-[9px]" })
                    }
                  ),
                  /* @__PURE__ */ e.jsx("span", { className: `flex-1 min-w-0 text-[13px] ${v.isDone ? "line-through text-text-tertiary font-medium" : "text-text-primary font-semibold"}`, children: v.text }),
                  !i && /* @__PURE__ */ e.jsx(
                    "button",
                    {
                      type: "button",
                      title: "Sil",
                      onClick: () => r.removeItem(v.id).catch((k) => F(k, "Madde silinemedi.")),
                      className: "flex shrink-0 items-center justify-center h-[26px] w-[26px] rounded-[7px] text-text-tertiary opacity-0 group-hover:opacity-100 hover:bg-negative-subtle hover:text-negative cursor-pointer",
                      children: /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-trash-can text-[11px]" })
                    }
                  )
                ] }, v.id)),
                !i && /* @__PURE__ */ e.jsx(
                  "input",
                  {
                    type: "text",
                    value: x,
                    onChange: (v) => h(v.target.value),
                    onKeyDown: (v) => {
                      v.key === "Enter" && N();
                    },
                    placeholder: "Yeni madde yaz ve Enter'a bas…",
                    className: "h-9 mt-1.5 px-3 rounded-[10px] border border-dashed border-strong bg-transparent text-text-primary text-[12.5px] focus:border-solid focus:border-focus focus:bg-surface-base focus:shadow-focus focus:outline-none"
                  }
                )
              ] })
            ] }),
            l
          ] }),
          /* @__PURE__ */ e.jsx("div", { className: n ? "min-w-0 min-h-0 overflow-y-auto custom-scrollbar" : "contents", children: /* @__PURE__ */ e.jsxs("section", { className: fa, children: [
            /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-3", children: [
              /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5", children: [
                /* @__PURE__ */ e.jsx("h2", { className: "text-[13.5px] font-bold text-text-primary", children: "Yorumlar & güncellemeler" }),
                /* @__PURE__ */ e.jsx("span", { className: "flex items-center justify-center h-5 min-w-[20px] px-[7px] rounded-full bg-primary-subtle text-primary text-[11px] font-extrabold", children: D.length })
              ] }),
              /* @__PURE__ */ e.jsx(ha, { label: "Yorumlar", open: c, onClick: () => g((v) => !v) })
            ] }),
            c && /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-[18px] mt-4", children: [
              /* @__PURE__ */ e.jsxs("div", { className: "relative flex gap-[11px] items-start", children: [
                /* @__PURE__ */ e.jsx(Dt, { name: o }),
                /* @__PURE__ */ e.jsxs("div", { className: `flex-1 min-w-0 flex flex-col rounded-[13px] border overflow-hidden transition-[border-color,box-shadow] duration-fast ${M ? "border-focus bg-surface-base shadow-focus" : "border-default bg-surface-raised"}`, children: [
                  /* @__PURE__ */ e.jsx(
                    "textarea",
                    {
                      rows: 2,
                      value: T,
                      onChange: (v) => $(v.target.value),
                      onFocus: () => se(!0),
                      onBlur: () => se(!1),
                      onKeyDown: (v) => {
                        v.key === "Enter" && (v.ctrlKey || v.metaKey) && (v.preventDefault(), C());
                      },
                      placeholder: "Bir yorum yazın… (Ctrl+Enter ile gönder)",
                      className: "w-full p-3 border-0 bg-transparent text-text-primary text-[13px] leading-[1.6] resize-none focus:outline-none"
                    }
                  ),
                  /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between px-2.5 py-[7px] border-t border-subtle bg-surface-base", children: [
                    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-0.5", children: [
                      /* @__PURE__ */ e.jsx(
                        "button",
                        {
                          type: "button",
                          title: "Kişi bahset",
                          "aria-label": "Kişi bahset",
                          "aria-haspopup": "dialog",
                          "aria-expanded": Q,
                          onMouseDown: (v) => v.preventDefault(),
                          onClick: () => Z((v) => !v),
                          className: `flex items-center justify-center h-7 w-7 rounded-[7px] hover:bg-surface-hover hover:text-primary cursor-pointer ${Q ? "text-primary" : "text-text-tertiary"}`,
                          children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-at text-[12px]" })
                        }
                      ),
                      /* @__PURE__ */ e.jsxs(
                        "label",
                        {
                          title: "Dosya ekle",
                          onMouseDown: (v) => v.preventDefault(),
                          className: `flex items-center justify-center h-7 w-7 rounded-[7px] hover:bg-surface-hover hover:text-primary cursor-pointer ${X.isUploading ? "text-primary" : "text-text-tertiary"}`,
                          children: [
                            /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${X.isUploading ? "fa-circle-notch fa-spin" : "fa-paperclip"} text-[12px]` }),
                            /* @__PURE__ */ e.jsx(
                              "input",
                              {
                                type: "file",
                                "aria-label": "Dosya ekle",
                                className: "sr-only",
                                disabled: X.isUploading || !d,
                                onChange: (v) => {
                                  var k;
                                  B((k = v.target.files) == null ? void 0 : k[0]), v.target.value = "";
                                }
                              }
                            )
                          ]
                        }
                      ),
                      [
                        { icon: "fa-regular fa-face-smile", title: "👍 ekle", add: " 👍 " }
                      ].map((v) => /* @__PURE__ */ e.jsx(
                        "button",
                        {
                          type: "button",
                          title: v.title,
                          onMouseDown: (k) => k.preventDefault(),
                          onClick: () => $((k) => k + v.add),
                          className: "flex items-center justify-center h-7 w-7 rounded-[7px] text-text-tertiary hover:bg-surface-hover hover:text-primary cursor-pointer",
                          children: /* @__PURE__ */ e.jsx("i", { className: `${v.icon} text-[12px]` })
                        },
                        v.title
                      ))
                    ] }),
                    /* @__PURE__ */ e.jsxs(
                      "button",
                      {
                        type: "button",
                        onClick: C,
                        disabled: !V,
                        className: `flex items-center gap-[7px] h-[30px] px-3.5 rounded-[9px] text-[12px] font-bold shadow-xs ${V ? "bg-primary text-white cursor-pointer hover:bg-primary-hover" : "bg-border-default text-text-tertiary cursor-not-allowed"}`,
                        children: [
                          /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${I ? "fa-circle-notch fa-spin" : "fa-paper-plane"} text-[10px]` }),
                          "Gönder"
                        ]
                      }
                    )
                  ] })
                ] }),
                Q && /* @__PURE__ */ e.jsxs(
                  "div",
                  {
                    role: "dialog",
                    "aria-label": "Bahsedilecek kişi",
                    onBlur: (v) => {
                      v.currentTarget.contains(v.relatedTarget) || Z(!1);
                    },
                    className: "absolute left-[43px] top-full z-20 mt-1 w-64 min-w-[200px] max-w-[calc(100%-43px)] rounded-[11px] border border-default bg-surface-base p-1.5 shadow-lg",
                    children: [
                      /* @__PURE__ */ e.jsx(
                        "input",
                        {
                          autoFocus: !0,
                          type: "text",
                          value: P,
                          onChange: (v) => L(v.target.value),
                          onKeyDown: (v) => {
                            v.key === "Escape" && (v.preventDefault(), Z(!1)), v.key === "Enter" && te[0] && (v.preventDefault(), oe(te[0]));
                          },
                          placeholder: "Kişi ara…",
                          "aria-label": "Kişi ara",
                          className: "mb-1 h-8 w-full rounded-[8px] border border-default bg-surface-raised px-2.5 text-[12px] text-text-primary focus:border-focus focus:outline-none"
                        }
                      ),
                      /* @__PURE__ */ e.jsxs("ul", { className: "m-0 max-h-56 list-none overflow-y-auto p-0", children: [
                        te.map((v) => /* @__PURE__ */ e.jsx("li", { children: /* @__PURE__ */ e.jsxs(
                          "button",
                          {
                            type: "button",
                            onClick: () => oe(v),
                            className: "w-full rounded-[7px] px-2.5 py-1.5 text-left text-[12.5px] text-text-primary hover:bg-surface-hover cursor-pointer",
                            children: [
                              Qe(v),
                              v.userName && Qe(v) !== v.userName && /* @__PURE__ */ e.jsxs("span", { className: "ml-1 text-[11px] text-text-tertiary", children: [
                                "(",
                                v.userName,
                                ")"
                              ] })
                            ]
                          }
                        ) }, v.id)),
                        !te.length && /* @__PURE__ */ e.jsx("li", { className: "px-2.5 py-2 text-[12px] text-text-tertiary", children: me ? "Eşleşen kişi yok" : "Yükleniyor…" })
                      ] })
                    ]
                  }
                )
              ] }),
              /* @__PURE__ */ e.jsx("div", { className: "flex flex-col gap-1", children: D.map((v) => /* @__PURE__ */ e.jsxs("div", { className: "flex gap-[11px] items-start py-3 border-t border-subtle", children: [
                /* @__PURE__ */ e.jsx(Dt, { name: v.authorName }),
                /* @__PURE__ */ e.jsxs("div", { className: "flex-1 min-w-0 flex flex-col gap-1.5", children: [
                  /* @__PURE__ */ e.jsxs("div", { className: "flex items-baseline gap-2.5 flex-wrap", children: [
                    /* @__PURE__ */ e.jsx("span", { className: "text-[12.5px] font-bold text-text-primary", children: v.authorName }),
                    /* @__PURE__ */ e.jsx("span", { className: "font-mono text-[10.5px] text-text-tertiary", children: ba(v.creationTime) })
                  ] }),
                  /* @__PURE__ */ e.jsx(jn, { text: v.text, attachments: X.attachments }),
                  /* @__PURE__ */ e.jsx("div", { className: "flex items-center gap-1.5 mt-[3px]", children: /* @__PURE__ */ e.jsxs(
                    "button",
                    {
                      type: "button",
                      onClick: () => {
                        z((k) => k === v.id ? null : v.id), U("");
                      },
                      className: "flex items-center gap-1.5 h-[26px] px-[9px] rounded-full text-text-tertiary text-[11px] font-semibold hover:bg-surface-hover hover:text-primary cursor-pointer",
                      children: [
                        /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-reply text-[10px]" }),
                        "Yanıtla"
                      ]
                    }
                  ) }),
                  R === v.id && /* @__PURE__ */ e.jsxs("div", { className: "flex gap-2 mt-2 animate-fade-in-fast", children: [
                    /* @__PURE__ */ e.jsx(
                      "input",
                      {
                        autoFocus: !0,
                        type: "text",
                        value: q,
                        onChange: (k) => U(k.target.value),
                        onKeyDown: (k) => {
                          k.key === "Enter" && Y(v.id);
                        },
                        placeholder: `@${v.authorName} kullanıcısına yanıt ver…`,
                        className: "flex-1 h-8 px-3 rounded-[9px] border border-focus bg-surface-base text-text-primary text-[12px] shadow-focus focus:outline-none"
                      }
                    ),
                    /* @__PURE__ */ e.jsx(
                      "button",
                      {
                        type: "button",
                        onClick: () => Y(v.id),
                        className: "h-8 px-3.5 rounded-[9px] bg-primary text-white text-[12px] font-bold cursor-pointer hover:bg-primary-hover",
                        children: "Yanıtla"
                      }
                    )
                  ] }),
                  (v.replies ?? []).map((k) => /* @__PURE__ */ e.jsxs("div", { className: "flex gap-[9px] mt-2.5 pl-3 border-l-2 border-default", children: [
                    /* @__PURE__ */ e.jsx(Dt, { name: k.authorName, size: 24 }),
                    /* @__PURE__ */ e.jsxs("div", { className: "min-w-0", children: [
                      /* @__PURE__ */ e.jsxs("div", { className: "flex items-baseline gap-2", children: [
                        /* @__PURE__ */ e.jsx("span", { className: "text-[12px] font-bold text-text-primary", children: k.authorName }),
                        /* @__PURE__ */ e.jsx("span", { className: "font-mono text-[10px] text-text-tertiary", children: ba(k.creationTime) })
                      ] }),
                      /* @__PURE__ */ e.jsx("p", { className: "mt-[3px] mb-0 text-[12.5px] leading-[1.6] text-text-secondary whitespace-pre-wrap", children: k.text })
                    ] })
                  ] }, k.id))
                ] })
              ] }, v.id)) })
            ] })
          ] }) })
        ]
      }
    )
  );
}
function wn({
  lastSavedAt: t,
  isDirty: s,
  isSaving: a,
  justSaved: r,
  onCancel: o,
  onSave: i,
  sticky: n = !1
}) {
  const l = t ? new Intl.DateTimeFormat("tr-TR", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit"
  }).format(new Date(t)) : "—", d = a ? "fa-solid fa-circle-notch fa-spin" : r ? "fa-solid fa-check" : "fa-regular fa-floppy-disk", u = a ? "Kaydediliyor…" : r ? "Kaydedildi" : "Kaydet", b = s && !a;
  return /* @__PURE__ */ e.jsxs("footer", { className: `${n ? "sticky bottom-0 z-10 " : ""}shrink-0 flex items-center justify-between gap-4 px-6 lt-860:px-4 py-3.5 border-t border-subtle bg-surface-base`, children: [
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-3.5 min-w-0 lt-560:hidden", children: [
      /* @__PURE__ */ e.jsxs("span", { className: "flex items-center gap-[7px] text-[11.5px] text-text-tertiary", children: [
        /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-clock text-[11px]" }),
        "Son kayıt: ",
        /* @__PURE__ */ e.jsx("strong", { className: "font-semibold text-text-secondary", children: l })
      ] }),
      s && /* @__PURE__ */ e.jsxs("span", { className: "flex items-center gap-[7px] text-[11.5px] font-semibold text-warning", children: [
        /* @__PURE__ */ e.jsx("span", { className: "h-[7px] w-[7px] rounded-full bg-warning animate-pulse" }),
        "Kaydedilmemiş değişiklikler var"
      ] })
    ] }),
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5 shrink-0", children: [
      /* @__PURE__ */ e.jsx(
        "button",
        {
          type: "button",
          onClick: o,
          disabled: a,
          className: "h-9 px-4 rounded-[10px] border border-default bg-surface-base text-text-secondary text-[13px] font-semibold hover:bg-surface-hover hover:text-text-primary cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed",
          children: "Vazgeç"
        }
      ),
      /* @__PURE__ */ e.jsxs(
        "button",
        {
          type: "button",
          onClick: i,
          disabled: !b,
          className: `flex items-center gap-2 h-9 px-[22px] rounded-[10px] text-white text-[13px] font-bold shadow-sm ${b ? "bg-primary hover:bg-primary-hover cursor-pointer" : "bg-border-strong cursor-not-allowed"}`,
          children: [
            /* @__PURE__ */ e.jsx("i", { className: `${d} text-[11px]` }),
            u
          ]
        }
      )
    ] })
  ] });
}
const kn = Object.fromEntries(at.map((t) => [t.code, t])), Cn = {
  "subtask-table": { desc: "Alt görevlerin sıralanabilir tablosu", bg: "bg-neutral-subtle", fg: "text-text-secondary" },
  "subtask-board": { desc: "Alt görevleri duruma göre sütunlarda taşı", bg: "bg-primary-subtle", fg: "text-primary" },
  calendar: { desc: "Görev ve alt görev tarihleri aylık ızgarada", bg: "bg-primary-subtle", fg: "text-primary" },
  forms: { desc: "Form bağla, yanıtları görevde topla", bg: "bg-primary-subtle", fg: "text-primary" },
  documents: { desc: "Göreve bağlı yazılı belgeler", bg: "bg-primary-subtle", fg: "text-primary" },
  checklist: { desc: "Alt görev ve onay kontrol listeleri", bg: "bg-success-subtle", fg: "text-success" },
  gantt: { desc: "İnteraktif zaman çizelgesi ve aşamalar", bg: "bg-primary-subtle", fg: "text-primary" },
  "time-tracking": { desc: "Canlı süre takibi, sayaç ve raporlama", bg: "bg-warning-subtle", fg: "text-warning" },
  dependencies: { desc: "Öncül ve ardıl görev bağlantıları", bg: "bg-neutral-subtle", fg: "text-text-secondary" },
  risks: { desc: "Risk matrisi ve önleyici aksiyonlar", bg: "bg-warning-subtle", fg: "text-warning" },
  approvals: { desc: "Çok adımlı yönetici onay akışları", bg: "bg-primary-subtle", fg: "text-primary" },
  dashboard: { desc: "Özel KPI ve performans widget panelleri", bg: "bg-primary-subtle", fg: "text-primary" },
  comments: { desc: "Görev yorumları ve @bahsetmeler", bg: "bg-primary-subtle", fg: "text-primary" },
  emails: { desc: "Görevle bağlantılı e-posta entegrasyonu", bg: "bg-primary-subtle", fg: "text-primary" },
  activity: { desc: "Tüm sistem olayları ve zaman akışı", bg: "bg-primary-subtle", fg: "text-primary" },
  history: { desc: "Kayıt bilgileri ve durum geçişleri", bg: "bg-neutral-subtle", fg: "text-text-secondary" },
  finance: { desc: "Maliyet merkezleri, bütçe ve harcamalar", bg: "bg-success-subtle", fg: "text-success" },
  gallery: { desc: "Göreve eklenen görsellerin ızgarası", bg: "bg-neutral-subtle", fg: "text-text-secondary" },
  ai: { desc: "Akıllı görev analizi, özet ve öneriler", bg: "bg-ai-subtle", fg: "text-ai-500" },
  automations: { desc: "Durum ve eylem tetikleyici kurallar", bg: "bg-ai-subtle", fg: "text-ai-500" },
  "custom-fields": { desc: "Göreve özel form alanları tanımlayın", bg: "bg-success-subtle", fg: "text-success" }
}, Tn = /* @__PURE__ */ new Set([
  "risks",
  "dashboard",
  "comments",
  "emails",
  "custom-fields",
  "approvals",
  "ai",
  "automations"
]), Dn = (t) => Tn.has(t);
function Sn(t) {
  const s = kn[t], a = Cn[t];
  return s ? {
    code: t,
    title: s.title,
    icon: s.icon,
    desc: (a == null ? void 0 : a.desc) ?? "",
    bg: (a == null ? void 0 : a.bg) ?? "bg-neutral-subtle",
    fg: (a == null ? void 0 : a.fg) ?? "text-text-secondary"
  } : null;
}
at.filter((t) => !t.hidden).length;
function ya({ code: t, onRemoveFeature: s, pickerEntries: a = [], onPickFeature: r, canRemove: o = !0, canAdd: i = !0 }) {
  const n = Sn(t) ?? { title: t, desc: "", icon: "fa-cube", bg: "bg-neutral-subtle", fg: "text-text-secondary" };
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col items-center gap-3 py-14 px-6 rounded-2xl border border-dashed border-strong bg-surface-base text-center", children: [
    /* @__PURE__ */ e.jsx("span", { className: `flex items-center justify-center h-14 w-14 rounded-2xl ${n.bg} ${n.fg}`, children: /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${n.icon} text-[22px]` }) }),
    /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-1.5 max-w-[420px]", children: [
      /* @__PURE__ */ e.jsx("span", { className: "text-[15px] font-extrabold tracking-[-.02em] text-text-primary", children: n.title }),
      n.desc && /* @__PURE__ */ e.jsx("span", { className: "text-[12.5px] leading-[1.6] text-text-secondary", children: n.desc }),
      /* @__PURE__ */ e.jsxs("span", { className: "flex items-center justify-center gap-[7px] mt-1.5 text-[11.5px] font-semibold text-text-tertiary", children: [
        /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-person-digging text-[11px]" }),
        "Bu sekme yapım aşamasında."
      ] })
    ] }),
    /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2.5 mt-1.5", children: [
      o && /* @__PURE__ */ e.jsxs(
        "button",
        {
          type: "button",
          onClick: () => s == null ? void 0 : s(t),
          className: "flex items-center gap-2 h-[34px] px-3.5 rounded-[10px] border border-default bg-surface-base text-text-secondary text-[12.5px] font-semibold cursor-pointer hover:bg-negative-subtle hover:border-negative hover:text-negative",
          children: [
            /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-xmark text-[10px]" }),
            "Bu özelliği kaldır"
          ]
        }
      ),
      i && /* @__PURE__ */ e.jsx(_t, { entries: a, onPick: r, children: /* @__PURE__ */ e.jsxs(
        "button",
        {
          type: "button",
          className: "flex items-center gap-2 h-[34px] px-3.5 rounded-[10px] bg-primary text-white text-[12.5px] font-bold cursor-pointer hover:bg-primary-hover",
          children: [
            /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-shapes text-[10px]" }),
            "Başka özellik ekle"
          ]
        }
      ) })
    ] })
  ] });
}
function Ha({ open: t, onClose: s, label: a, children: r }) {
  return /* @__PURE__ */ e.jsx(
    $s,
    {
      open: t,
      onOpenChange: (o) => {
        o || s == null || s();
      },
      children: /* @__PURE__ */ e.jsxs(Ps, { children: [
        /* @__PURE__ */ e.jsx(Es, { className: "fixed inset-0", style: { pointerEvents: "none" } }),
        /* @__PURE__ */ e.jsx(Bs, { asChild: !0, "aria-describedby": void 0, children: /* @__PURE__ */ e.jsxs("div", { className: "fixed inset-0 z-modal", children: [
          /* @__PURE__ */ e.jsx(Is, { className: "sr-only", children: a }),
          r
        ] }) })
      ] })
    }
  );
}
const $n = [
  { key: "subtasks", label: "Alt görevler", countKey: "subtasks", unit: "alt görev" },
  { key: "checklist", label: "Kontrol listesi", countKey: "checklist", unit: "madde" },
  { key: "comments", label: "Yorumlar", countKey: "comments", unit: "yorum" },
  { key: "files", label: "Dosyalar", countKey: "files", unit: "dosya" },
  { key: "keepAssignee", label: "Sorumluyu koru", desc: "Aksi halde atanmamış gelir" },
  { key: "keepLinks", label: "Bağımlılıkları koru", desc: "Öncül / ardıl bağlantılar" },
  { key: "shiftDates", label: "Tarihleri bugüne kaydır", desc: "Başlangıç ve son tarih ötelenir" }
], ga = {
  subtasks: !0,
  checklist: !0,
  comments: !1,
  files: !0,
  keepAssignee: !0,
  keepLinks: !0,
  shiftDates: !1
};
function Pn({ on: t, onClick: s, label: a }) {
  return /* @__PURE__ */ e.jsx(
    "button",
    {
      type: "button",
      role: "switch",
      "aria-checked": t,
      "aria-label": a,
      onClick: s,
      className: `relative shrink-0 h-[22px] w-[38px] p-0 border-0 rounded-full cursor-pointer transition-colors duration-fast ${t ? "bg-primary" : "bg-border-strong"}`,
      children: /* @__PURE__ */ e.jsx(
        "span",
        {
          className: "absolute top-[3px] h-4 w-4 rounded-full bg-white shadow-sm transition-[left] duration-[160ms] ease-[cubic-bezier(.16,1,.3,1)]",
          style: { left: t ? 19 : 3 }
        }
      )
    }
  );
}
function En({
  open: t,
  mode: s = "move",
  onClose: a,
  onConfirm: r,
  projectOptions: o = [],
  currentProjectId: i,
  counts: n = {},
  onCreateProject: l
}) {
  const [d, u] = p.useState(s), [b, f] = p.useState([]), [x, h] = p.useState(""), [m, j] = p.useState(""), [y, N] = p.useState(ga), [c, g] = p.useState(!1);
  p.useEffect(() => {
    t && (u(s), f([]), h(""), j(""), N(ga));
  }, [t, s]);
  const T = p.useMemo(
    () => o.filter((P) => P.value && P.value !== i),
    [o, i]
  ), $ = T.filter((P) => !x || P.label.toLowerCase().includes(x.toLowerCase())), M = T.length > 0 && b.length === T.length;
  if (!t) return null;
  const se = (P) => f((L) => L.includes(P) ? L.filter((J) => J !== P) : [...L, P]), I = (P) => {
    var L;
    return ((L = o.find((J) => J.value === P)) == null ? void 0 : L.label) ?? "";
  }, O = async () => {
    const P = m.trim();
    if (!(!P || c)) {
      g(!0);
      try {
        const L = await (l == null ? void 0 : l(P));
        L && f((J) => [...J, L]), j("");
      } catch (L) {
        F(L, "Proje oluşturulamadı.");
      } finally {
        g(!1);
      }
    }
  }, R = async () => {
    if (!(!b.length || c)) {
      g(!0);
      try {
        await (r == null ? void 0 : r({ mode: d, targetProjectIds: b, include: y }));
      } finally {
        g(!1);
      }
    }
  }, z = d === "move", q = b.length, U = z ? q > 1 ? "Taşı ve kopyala" : "Taşı" : q > 1 ? `${q} projeye kopyala` : "Kopyala", _ = Object.values(y).filter(Boolean).length, G = b.map(I).filter(Boolean), Q = G.length ? `${G.length > 2 ? `${G.slice(0, 2).join(", ")} +${G.length - 2}` : G.join(", ")} · ${_} seçenek açık` : `Proje seçilmedi · ${_} seçenek açık`, Z = (P) => `flex items-center gap-[7px] h-[30px] px-[15px] rounded-lg border-0 text-[12.5px] font-bold cursor-pointer ${P ? "bg-surface-base text-primary shadow-xs" : "bg-transparent text-text-tertiary"}`;
  return /* @__PURE__ */ e.jsx(Ha, { open: t, onClose: a, label: z ? "Başka projeye taşı" : "Başka projelere kopyala", children: /* @__PURE__ */ e.jsx(
    "div",
    {
      "data-apya-overlay": !0,
      className: "absolute inset-0 flex items-center justify-center p-6 bg-surface-overlay backdrop-blur-sm animate-fade-in-fast",
      onClick: a,
      role: "presentation",
      children: /* @__PURE__ */ e.jsxs(
        "div",
        {
          role: "dialog",
          "aria-modal": "true",
          "aria-label": z ? "Başka projeye taşı" : "Başka projelere kopyala",
          onClick: (P) => P.stopPropagation(),
          className: "flex flex-col w-full max-w-[760px] max-h-[88vh] rounded-[20px] border border-default bg-surface-base shadow-xl overflow-hidden animate-dialog-in",
          children: [
            /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-4 px-[22px] pt-5 pb-4 border-b border-subtle", children: [
              /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-3 min-w-0", children: [
                /* @__PURE__ */ e.jsx("span", { className: "flex shrink-0 items-center justify-center h-10 w-10 rounded-[13px] bg-primary-subtle text-primary", children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-folder-tree text-base" }) }),
                /* @__PURE__ */ e.jsxs("div", { className: "min-w-0", children: [
                  /* @__PURE__ */ e.jsx("h3", { className: "m-0 text-base font-extrabold tracking-[-.02em] text-text-primary", children: z ? "Başka projeye taşı" : "Başka projelere kopyala" }),
                  /* @__PURE__ */ e.jsx("p", { className: "mt-0.5 mb-0 text-[12px] leading-[1.5] text-text-tertiary", children: z ? "Görev ilk seçtiğiniz projeye taşınır; birden fazla seçerseniz kalanlara kopya oluşturulur." : "Görevin kopyası seçtiğiniz her projede oluşturulur; bu görev yerinde kalır." })
                ] })
              ] }),
              /* @__PURE__ */ e.jsx(
                "button",
                {
                  type: "button",
                  onClick: a,
                  "aria-label": "Kapat",
                  className: "flex shrink-0 items-center justify-center h-[34px] w-[34px] rounded-[10px] text-text-tertiary hover:bg-surface-hover hover:text-text-primary cursor-pointer",
                  children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-xmark text-[15px]" })
                }
              )
            ] }),
            /* @__PURE__ */ e.jsx("div", { className: "px-[22px] pt-3.5", children: /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-1 p-[3px] w-max rounded-[11px] bg-neutral-subtle", children: [
              /* @__PURE__ */ e.jsxs("button", { type: "button", onClick: () => u("move"), className: Z(z), children: [
                /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-right-left text-[10px]" }),
                "Taşı"
              ] }),
              /* @__PURE__ */ e.jsxs("button", { type: "button", onClick: () => u("copy"), className: Z(!z), children: [
                /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-clone text-[10px]" }),
                "Kopyala"
              ] })
            ] }) }),
            /* @__PURE__ */ e.jsxs("div", { className: "flex-1 grid grid-cols-2 lt-860:grid-cols-1 gap-5 items-start px-[22px] pt-4 pb-5 overflow-y-auto custom-scrollbar", children: [
              /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-[9px] min-w-0", children: [
                /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-2.5", children: [
                  /* @__PURE__ */ e.jsxs("span", { className: "text-[10.5px] font-extrabold uppercase tracking-[.08em] text-text-tertiary", children: [
                    "Hedef projeler · ",
                    q
                  ] }),
                  /* @__PURE__ */ e.jsx(
                    "button",
                    {
                      type: "button",
                      onClick: () => f(M ? [] : T.map((P) => P.value)),
                      className: "p-0 border-0 bg-transparent text-primary text-[11px] font-bold cursor-pointer hover:underline",
                      children: M ? "Seçimi temizle" : "Tümünü seç"
                    }
                  )
                ] }),
                /* @__PURE__ */ e.jsxs("div", { className: "relative", children: [
                  /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-magnifying-glass absolute left-3 top-1/2 -translate-y-1/2 text-[11px] text-text-tertiary" }),
                  /* @__PURE__ */ e.jsx(
                    "input",
                    {
                      type: "text",
                      value: x,
                      onChange: (P) => h(P.target.value),
                      placeholder: "Proje ara…",
                      className: "w-full h-[38px] pl-[33px] pr-3 rounded-[10px] border border-default bg-neutral-subtle text-text-primary text-[12.5px] focus:border-focus focus:bg-surface-base focus:shadow-focus focus:outline-none"
                    }
                  )
                ] }),
                /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-1.5 max-h-[240px] overflow-y-auto custom-scrollbar", children: [
                  $.map((P) => {
                    const L = b.includes(P.value), J = z && b[0] === P.value;
                    return /* @__PURE__ */ e.jsxs(
                      "button",
                      {
                        type: "button",
                        onClick: () => se(P.value),
                        className: `flex items-center gap-[11px] px-3 py-[11px] rounded-[11px] border text-left cursor-pointer hover:border-focus ${L ? "border-primary bg-primary-subtle" : "border-subtle bg-surface-base"}`,
                        children: [
                          /* @__PURE__ */ e.jsx("span", { className: `flex shrink-0 items-center justify-center h-[18px] w-[18px] rounded-[5px] border-[1.5px] text-white ${L ? "bg-primary border-primary" : "bg-transparent border-strong"}`, children: L && /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-check text-[9px]" }) }),
                          /* @__PURE__ */ e.jsx("span", { className: "h-2.5 w-2.5 shrink-0 rounded-[3px] bg-primary" }),
                          /* @__PURE__ */ e.jsx("span", { className: "flex-1 min-w-0 text-[12.5px] font-semibold text-text-primary truncate", children: P.label }),
                          J && /* @__PURE__ */ e.jsx("span", { className: "flex shrink-0 items-center h-5 px-2 rounded-md bg-primary text-white text-[10px] font-extrabold", children: "TAŞINACAK" })
                        ]
                      },
                      P.value
                    );
                  }),
                  $.length === 0 && /* @__PURE__ */ e.jsx("div", { className: "py-6 text-center text-[12px] text-text-tertiary", children: "Uygun proje bulunamadı." })
                ] }),
                /* @__PURE__ */ e.jsxs("div", { className: "flex gap-[7px] mt-1", children: [
                  /* @__PURE__ */ e.jsx(
                    "input",
                    {
                      type: "text",
                      value: m,
                      onChange: (P) => j(P.target.value),
                      onKeyDown: (P) => {
                        P.key === "Enter" && (P.preventDefault(), O());
                      },
                      placeholder: "Yeni proje adı…",
                      className: "flex-1 min-w-0 h-9 px-3 rounded-[10px] border border-dashed border-strong bg-transparent text-text-primary text-[12.5px] focus:border-solid focus:border-focus focus:bg-surface-base focus:shadow-focus focus:outline-none"
                    }
                  ),
                  /* @__PURE__ */ e.jsx(
                    "button",
                    {
                      type: "button",
                      title: "Yeni proje oluştur",
                      onClick: O,
                      disabled: !m.trim() || c,
                      className: "flex shrink-0 items-center justify-center h-9 w-9 rounded-[10px] bg-primary-subtle text-primary cursor-pointer hover:bg-primary hover:text-white disabled:opacity-50 disabled:cursor-not-allowed",
                      children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-folder-plus text-[12px]" })
                    }
                  )
                ] }),
                z && q > 1 && /* @__PURE__ */ e.jsxs("div", { className: "flex items-start gap-[9px] px-3 py-[11px] rounded-[11px] border border-warning bg-warning-subtle", children: [
                  /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-circle-info text-[12px] text-warning mt-px" }),
                  /* @__PURE__ */ e.jsxs("span", { className: "text-[11.5px] leading-[1.5] text-text-secondary", children: [
                    "Taşıma tek hedefe yapılır: ",
                    /* @__PURE__ */ e.jsx("strong", { className: "font-bold text-text-primary", children: "ilk seçtiğiniz proje" }),
                    " hedef olur, kalan projelere kopya oluşturulur."
                  ] })
                ] })
              ] }),
              /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-[9px] min-w-0", children: [
                /* @__PURE__ */ e.jsx("span", { className: "text-[10.5px] font-extrabold uppercase tracking-[.08em] text-text-tertiary", children: "Neler taşınsın?" }),
                /* @__PURE__ */ e.jsx("div", { className: "flex flex-col gap-0.5", children: $n.map((P) => /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-3 px-2.5 py-[9px] rounded-[10px] hover:bg-surface-raised", children: [
                  /* @__PURE__ */ e.jsxs("div", { className: "flex-1 min-w-0 flex flex-col gap-px", children: [
                    /* @__PURE__ */ e.jsx("span", { className: "text-[12.5px] font-semibold text-text-primary", children: P.label }),
                    /* @__PURE__ */ e.jsx("span", { className: "text-[11px] text-text-tertiary", children: P.countKey ? `${n[P.countKey] ?? 0} ${P.unit}` : P.desc })
                  ] }),
                  /* @__PURE__ */ e.jsx(
                    Pn,
                    {
                      on: y[P.key],
                      label: P.label,
                      onClick: () => N((L) => ({ ...L, [P.key]: !L[P.key] }))
                    }
                  )
                ] }, P.key)) })
              ] })
            ] }),
            /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-3.5 px-[22px] py-3.5 border-t border-subtle bg-surface-raised", children: [
              /* @__PURE__ */ e.jsx("span", { className: "min-w-0 truncate text-[11.5px] text-text-tertiary", children: Q }),
              /* @__PURE__ */ e.jsxs("div", { className: "flex gap-2.5 shrink-0", children: [
                /* @__PURE__ */ e.jsx(
                  "button",
                  {
                    type: "button",
                    onClick: a,
                    className: "h-9 px-4 rounded-[10px] border border-default bg-surface-base text-text-secondary text-[12.5px] font-semibold hover:bg-surface-hover hover:text-text-primary cursor-pointer",
                    children: "Vazgeç"
                  }
                ),
                /* @__PURE__ */ e.jsxs(
                  "button",
                  {
                    type: "button",
                    onClick: R,
                    disabled: !q || c,
                    className: `flex items-center gap-2 h-9 px-5 rounded-[10px] text-white text-[12.5px] font-bold shadow-sm ${q && !c ? "bg-primary hover:bg-primary-hover cursor-pointer" : "bg-border-strong cursor-not-allowed"}`,
                    children: [
                      /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${c ? "fa-circle-notch fa-spin" : "fa-arrow-right"} text-[10px]` }),
                      U
                    ]
                  }
                )
              ] })
            ] })
          ]
        }
      )
    }
  ) });
}
const Bn = [
  { code: "general", title: "Genel", icon: "fa-circle-info" },
  { code: "checklist", title: "Kontrol", icon: "fa-square-check" },
  { code: "comments", title: "Yorumlar", icon: "fa-comments" },
  { code: "files", title: "Dosyalar", icon: "fa-paperclip" }
], He = {
  pdf: { icon: "fa-file-pdf", bg: "bg-negative-subtle", fg: "text-negative" },
  img: { icon: "fa-image", bg: "bg-primary-subtle", fg: "text-primary" },
  doc: { icon: "fa-file-word", bg: "bg-primary-subtle", fg: "text-primary" },
  code: { icon: "fa-file-code", bg: "bg-success-subtle", fg: "text-success" },
  other: { icon: "fa-file", bg: "bg-neutral-subtle", fg: "text-text-secondary" }
};
function In(t = "") {
  var a;
  const s = (a = t.split(".").pop()) == null ? void 0 : a.toLowerCase();
  return s === "pdf" ? He.pdf : ["png", "jpg", "jpeg", "gif", "webp", "svg"].includes(s) ? He.img : ["doc", "docx", "odt", "rtf"].includes(s) ? He.doc : ["json", "js", "ts", "cs", "xml", "yml", "yaml"].includes(s) ? He.code : He.other;
}
const Fn = (t) => t ? t < 1024 ? `${t} B` : t < 1024 * 1024 ? `${Math.round(t / 1024)} KB` : `${(t / 1024 / 1024).toLocaleString("tr-TR", { minimumFractionDigits: 1, maximumFractionDigits: 1 })} MB` : "—", An = (t) => t ? new Intl.DateTimeFormat("tr-TR", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" }).format(new Date(t)) : "—", zn = (t) => t ? new Intl.DateTimeFormat("tr-TR", { day: "2-digit", month: "2-digit" }).format(new Date(t)) : "—";
function St({ name: t, size: s = 22 }) {
  return /* @__PURE__ */ e.jsx(
    "span",
    {
      className: "flex shrink-0 items-center justify-center rounded-full text-[color:var(--apya-avatar-fg)] font-bold",
      style: { height: s, width: s, background: tt(t), fontSize: s * 0.4 },
      children: et(t)
    }
  );
}
function ct({ label: t, children: s }) {
  return /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-1.5 min-w-0", children: [
    /* @__PURE__ */ e.jsx("span", { className: "text-[10px] font-bold uppercase tracking-[.08em] text-text-tertiary", children: t }),
    s
  ] });
}
function Ln({
  subtaskId: t,
  parentCode: s,
  onClose: a,
  onOpenFull: r,
  onDeleted: o,
  currentUserName: i = "Ben"
}) {
  var X, B, ce;
  const n = ie(), { data: l } = Rt(t), d = Yt(t), u = gt(t), [b, f] = p.useState("general"), [x, h] = p.useState(""), [m, j] = p.useState(""), [y, N] = p.useState(""), c = p.useRef(null), g = p.useRef(null);
  l && g.current !== l.id && (g.current = l.id, h(l.description ?? ""));
  const { data: T = [] } = H({
    queryKey: ["task-comments", t],
    queryFn: () => {
      var C, Y, V, v;
      return Promise.resolve((v = (V = (Y = (C = window == null ? void 0 : window.apya) == null ? void 0 : C.platform) == null ? void 0 : Y.tasks) == null ? void 0 : V.task) == null ? void 0 : v.getComments(t));
    },
    enabled: !!t,
    staleTime: 1e4,
    meta: { persist: !1 }
  });
  if (p.useEffect(() => {
    const C = (Y) => {
      Y.key === "Escape" && (Y.stopPropagation(), a == null || a());
    };
    return window.addEventListener("keydown", C), () => window.removeEventListener("keydown", C);
  }, [a]), !l) return null;
  const { canEdit: $, canChangeStatus: M, canDelete: se } = Ze(l), I = (ce = (B = (X = window == null ? void 0 : window.apya) == null ? void 0 : X.platform) == null ? void 0 : B.tasks) == null ? void 0 : ce.task, O = ge(l.status), R = bt(l.priority), z = d.items ?? [], q = z.filter((C) => C.isDone).length, U = z.length ? Math.round(q / z.length * 100) : 0, _ = u.attachments ?? [], G = { checklist: z.length, comments: T.length, files: _.length }, Q = async () => {
    await n.invalidateQueries({ queryKey: ["task-detail", t] });
  }, Z = async (C) => {
    try {
      await Promise.resolve(C()), await Q();
    } catch (Y) {
      F(Y, "Alt görev güncellenemedi.");
    }
  }, P = (C) => Z(() => I.update(l.id, At(l, C))), L = () => Z(() => I.updateStatus(l.id, l.status >= 4 ? 1 : l.status + 1)), J = () => Z(() => I.setPriority(l.id, l.priority >= 4 ? 1 : l.priority + 1)), me = () => {
    (l.description ?? "") !== x && P({ description: x || null });
  }, de = async () => {
    const C = m.trim();
    if (C) {
      j("");
      try {
        await d.addItem(C);
      } catch (Y) {
        F(Y, "Madde eklenemedi.");
      }
    }
  }, te = async () => {
    const C = y.trim();
    if (C) {
      N("");
      try {
        await Promise.resolve(I.addComment(l.id, C)), await n.invalidateQueries({ queryKey: ["task-comments", t] });
      } catch (Y) {
        F(Y, "Yorum gönderilemedi.");
      }
    }
  }, oe = async () => {
    if (window.confirm("Bu alt görevi silmek istediğinize emin misiniz?"))
      try {
        await Promise.resolve(I.delete(l.id)), o == null || o(l.id), a == null || a();
      } catch (C) {
        F(C, "Alt görev silinemedi.");
      }
  }, D = "flex items-center justify-center h-[30px] w-[30px] rounded-lg text-text-tertiary cursor-pointer";
  return /* @__PURE__ */ e.jsxs(Ha, { open: !0, onClose: a, label: `${l.code} alt görev detayı`, children: [
    /* @__PURE__ */ e.jsx(
      "div",
      {
        "data-apya-overlay": !0,
        className: "absolute inset-0 bg-surface-overlay animate-fade-in-fast",
        onClick: a,
        role: "presentation"
      }
    ),
    /* @__PURE__ */ e.jsxs(
      "aside",
      {
        role: "dialog",
        "aria-modal": "true",
        "aria-label": `${l.code} alt görev detayı`,
        "data-apya-overlay": !0,
        className: "fixed top-0 right-0 bottom-0 z-modal flex flex-col w-full max-w-[520px] bg-surface-base border-l border-default shadow-xl animate-sheet-nudge",
        children: [
          /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-3 px-5 pt-[18px] pb-3.5 border-b border-subtle shrink-0", children: [
            /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-3", children: [
              /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-2 min-w-0 text-[11.5px] text-text-tertiary", children: [
                /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-diagram-project text-[11px]" }),
                /* @__PURE__ */ e.jsxs("span", { className: "truncate", children: [
                  s,
                  " · alt görev"
                ] })
              ] }),
              /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-1 shrink-0", children: [
                /* @__PURE__ */ e.jsx(
                  "button",
                  {
                    type: "button",
                    title: "Tam detayda aç",
                    onClick: () => r == null ? void 0 : r(l.id),
                    className: `${D} hover:bg-surface-hover hover:text-primary`,
                    children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-up-right-from-square text-[11px]" })
                  }
                ),
                se && /* @__PURE__ */ e.jsx(
                  "button",
                  {
                    type: "button",
                    title: "Alt görevi sil",
                    onClick: oe,
                    className: `${D} hover:bg-negative-subtle hover:text-negative`,
                    children: /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-trash-can text-[11px]" })
                  }
                ),
                /* @__PURE__ */ e.jsx(
                  "button",
                  {
                    type: "button",
                    title: "Kapat",
                    onClick: a,
                    className: `${D} hover:bg-surface-hover hover:text-text-primary`,
                    children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-xmark text-[13px]" })
                  }
                )
              ] })
            ] }),
            /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-[7px] flex-wrap", children: [
              /* @__PURE__ */ e.jsx("span", { className: "flex items-center gap-1.5 h-6 px-[9px] rounded-[7px] border border-primary bg-primary-subtle text-primary font-mono text-[10.5px] font-bold tracking-[.04em]", children: l.code }),
              /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  onClick: L,
                  title: "Durumu değiştir",
                  disabled: !M,
                  className: `flex items-center gap-1.5 h-6 px-[9px] rounded-[7px] text-[11.5px] font-bold ${M ? "cursor-pointer" : "cursor-default"} ${O.bg} ${O.fg}`,
                  children: [
                    /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${O.icon} text-[10px]` }),
                    O.label
                  ]
                }
              ),
              /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  onClick: J,
                  title: "Önceliği değiştir",
                  disabled: !$,
                  className: `flex items-center gap-1.5 h-6 px-[9px] rounded-[7px] text-[11.5px] font-bold ${$ ? "cursor-pointer" : "cursor-default"} ${R.bg} ${R.fg}`,
                  children: [
                    /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${R.icon} text-[10px]` }),
                    R.label
                  ]
                }
              ),
              (l.tags ?? []).map((C) => /* @__PURE__ */ e.jsx("span", { className: "flex items-center h-6 px-[9px] rounded-[7px] border border-default bg-neutral-subtle text-text-secondary text-[11px] font-semibold", children: C.name }, C.id ?? C.name)),
              !$ && /* @__PURE__ */ e.jsxs(
                "span",
                {
                  title: "Bu alt görevi yalnız oluşturan, atanan kişi ya da ekip yöneticisi düzenleyebilir. Yorum yazabilirsiniz.",
                  className: "flex items-center gap-1.5 h-6 px-[9px] rounded-[7px] border border-subtle bg-neutral-subtle text-text-secondary text-[11px] font-semibold",
                  children: [
                    /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-lock text-[10px]" }),
                    "Salt okunur"
                  ]
                }
              )
            ] }),
            /* @__PURE__ */ e.jsx("h2", { className: "m-0 text-[18px] font-extrabold tracking-[-.02em] leading-[1.3] text-text-primary", children: l.title }),
            /* @__PURE__ */ e.jsxs("div", { className: "grid grid-cols-[repeat(auto-fit,minmax(120px,1fr))] gap-3 pt-1", children: [
              /* @__PURE__ */ e.jsx(ct, { label: "Sorumlu", children: /* @__PURE__ */ e.jsxs("span", { className: "flex items-center gap-[7px] min-w-0", children: [
                /* @__PURE__ */ e.jsx(St, { name: l.assigneeName }),
                /* @__PURE__ */ e.jsx("span", { className: "text-[12.5px] font-semibold text-text-primary truncate", children: l.assigneeName || "Atanmamış" })
              ] }) }),
              /* @__PURE__ */ e.jsx(ct, { label: "Son tarih", children: /* @__PURE__ */ e.jsxs("span", { className: "flex items-center gap-[7px] h-[22px] text-[12.5px] font-semibold text-text-primary", children: [
                /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-calendar text-[11px] text-text-tertiary" }),
                zn(l.dueDate)
              ] }) }),
              /* @__PURE__ */ e.jsx(ct, { label: "Süre", children: /* @__PURE__ */ e.jsxs("span", { className: "flex items-center h-[22px] font-mono text-[12.5px] font-bold text-text-primary", children: [
                l.spentHours ?? 0,
                "s",
                /* @__PURE__ */ e.jsxs("span", { className: "font-medium text-text-tertiary", children: [
                  " / ",
                  l.estimatedHours != null ? `${l.estimatedHours}s` : "—"
                ] })
              ] }) }),
              /* @__PURE__ */ e.jsx(ct, { label: "İlerleme", children: /* @__PURE__ */ e.jsxs("span", { className: "flex flex-col gap-1.5 pt-[3px]", children: [
                /* @__PURE__ */ e.jsxs("span", { className: "font-mono text-[12.5px] font-bold text-text-primary", children: [
                  "%",
                  U
                ] }),
                /* @__PURE__ */ e.jsx("span", { className: "block h-[5px] rounded-full bg-neutral-subtle overflow-hidden", children: /* @__PURE__ */ e.jsx("span", { className: "block h-full rounded-full bg-success", style: { width: `${U}%` } }) })
              ] }) })
            ] })
          ] }),
          /* @__PURE__ */ e.jsx("div", { className: "flex items-center gap-1 px-5 py-2.5 border-b border-subtle shrink-0 overflow-x-auto custom-scrollbar", children: Bn.map((C) => {
            const Y = b === C.code, V = G[C.code] ?? 0;
            return /* @__PURE__ */ e.jsxs(
              "button",
              {
                type: "button",
                onClick: () => f(C.code),
                className: `flex shrink-0 items-center gap-[7px] h-8 px-3 rounded-[9px] text-[12.5px] whitespace-nowrap cursor-pointer ${Y ? "bg-primary-subtle text-primary font-bold" : "text-text-secondary font-medium hover:bg-surface-hover"}`,
                children: [
                  /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${C.icon} text-[11px] opacity-85` }),
                  /* @__PURE__ */ e.jsx("span", { children: C.title }),
                  V > 0 && /* @__PURE__ */ e.jsx("span", { className: "flex items-center justify-center h-4 min-w-[16px] px-1 rounded-full bg-neutral-subtle text-text-tertiary text-[10px] font-extrabold", children: V })
                ]
              },
              C.code
            );
          }) }),
          /* @__PURE__ */ e.jsxs("div", { className: "flex-1 overflow-y-auto custom-scrollbar px-5 py-[18px] bg-surface-raised", children: [
            b === "general" && /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-2", children: [
              /* @__PURE__ */ e.jsx("span", { className: "text-[12px] font-bold text-text-primary", children: "Açıklama" }),
              /* @__PURE__ */ e.jsx(
                "textarea",
                {
                  rows: 7,
                  value: x,
                  onChange: (C) => h(C.target.value),
                  onBlur: $ ? me : void 0,
                  readOnly: !$,
                  placeholder: $ ? "Bu alt görevin detayları…" : "Açıklama yok.",
                  className: "w-full p-3 rounded-xl border border-default bg-surface-base text-text-primary text-[13px] leading-[1.65] resize-y focus:border-focus focus:shadow-focus focus:outline-none"
                }
              ),
              /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-[9px] mt-1.5 p-3 rounded-xl border border-subtle bg-surface-base", children: [
                /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-circle-info text-[12px] text-text-tertiary" }),
                /* @__PURE__ */ e.jsxs("span", { className: "text-[11.5px] leading-[1.5] text-text-secondary", children: [
                  "Alt görevler ana görevin sekme setini paylaşmaz; kontrol listesi, yorum ve dosya yeterlidir. Daha fazlası gerekiyorsa ",
                  /* @__PURE__ */ e.jsx("strong", { className: "font-bold text-text-primary", children: "Tam detayda aç" }),
                  "."
                ] })
              ] })
            ] }),
            b === "checklist" && /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-[9px]", children: [
              /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between", children: [
                /* @__PURE__ */ e.jsx("span", { className: "text-[12px] font-bold text-text-primary", children: "Kontrol listesi" }),
                /* @__PURE__ */ e.jsxs("span", { className: "font-mono text-[11px] font-bold text-text-tertiary", children: [
                  q,
                  "/",
                  z.length
                ] })
              ] }),
              /* @__PURE__ */ e.jsx("div", { className: "h-[5px] rounded-full bg-neutral-subtle overflow-hidden", children: /* @__PURE__ */ e.jsx("div", { className: "h-full rounded-full bg-success", style: { width: `${U}%` } }) }),
              /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-[3px] mt-1", children: [
                z.map((C) => /* @__PURE__ */ e.jsxs("div", { className: "group flex items-center gap-[11px] px-[11px] py-[9px] rounded-[10px] border border-subtle bg-surface-base hover:border-default", children: [
                  /* @__PURE__ */ e.jsx(
                    "button",
                    {
                      type: "button",
                      "aria-label": "Tamamlandı işaretle",
                      onClick: () => d.toggleItem(C.id),
                      disabled: !$,
                      className: `flex shrink-0 items-center justify-center h-[18px] w-[18px] p-0 rounded-[5px] border-[1.5px] text-white ${$ ? "cursor-pointer" : "cursor-default"} ${C.isDone ? "bg-success border-success" : "bg-transparent border-strong"}`,
                      children: C.isDone && /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-check text-[9px]" })
                    }
                  ),
                  /* @__PURE__ */ e.jsx("span", { className: `flex-1 min-w-0 text-[12.5px] font-semibold ${C.isDone ? "line-through text-text-tertiary" : "text-text-primary"}`, children: C.text }),
                  $ && /* @__PURE__ */ e.jsx(
                    "button",
                    {
                      type: "button",
                      "aria-label": "Maddeyi sil",
                      onClick: () => d.removeItem(C.id),
                      className: "flex shrink-0 items-center justify-center h-6 w-6 rounded-md text-text-tertiary opacity-0 group-hover:opacity-100 hover:bg-negative-subtle hover:text-negative cursor-pointer",
                      children: /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-trash-can text-[10px]" })
                    }
                  )
                ] }, C.id)),
                $ && /* @__PURE__ */ e.jsx(
                  "input",
                  {
                    type: "text",
                    value: m,
                    onChange: (C) => j(C.target.value),
                    onKeyDown: (C) => {
                      C.key === "Enter" && de();
                    },
                    placeholder: "Yeni madde yaz ve Enter'a bas…",
                    className: "h-9 mt-1 px-3 rounded-[10px] border border-dashed border-strong bg-transparent text-text-primary text-[12.5px] focus:border-solid focus:border-focus focus:bg-surface-base focus:shadow-focus focus:outline-none"
                  }
                )
              ] })
            ] }),
            b === "comments" && /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-3.5", children: [
              /* @__PURE__ */ e.jsxs("div", { className: "flex gap-[9px] items-start", children: [
                /* @__PURE__ */ e.jsx(St, { name: i, size: 30 }),
                /* @__PURE__ */ e.jsx(
                  "textarea",
                  {
                    rows: 2,
                    value: y,
                    onChange: (C) => N(C.target.value),
                    onKeyDown: (C) => {
                      C.key === "Enter" && !C.shiftKey && (C.preventDefault(), te());
                    },
                    placeholder: "Yorum yaz ve Enter'a bas…",
                    className: "flex-1 min-w-0 px-3 py-2.5 rounded-[11px] border border-default bg-surface-base text-text-primary text-[12.5px] leading-[1.6] resize-none focus:border-focus focus:shadow-focus focus:outline-none"
                  }
                ),
                /* @__PURE__ */ e.jsx(
                  "button",
                  {
                    type: "button",
                    onClick: te,
                    "aria-label": "Yorumu gönder",
                    className: `flex shrink-0 items-center justify-center h-[34px] w-[34px] rounded-[10px] ${y.trim() ? "bg-primary text-white cursor-pointer hover:bg-primary-hover" : "bg-border-default text-text-tertiary cursor-not-allowed"}`,
                    children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-paper-plane text-[11px]" })
                  }
                )
              ] }),
              T.length === 0 ? /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col items-center gap-[7px] py-7 rounded-xl border border-dashed border-default", children: [
                /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-comments text-xl text-text-tertiary" }),
                /* @__PURE__ */ e.jsx("span", { className: "text-[12px] text-text-tertiary", children: "Henüz yorum yok" })
              ] }) : T.map((C) => /* @__PURE__ */ e.jsxs("div", { className: "flex gap-2.5 items-start p-3 rounded-xl border border-subtle bg-surface-base", children: [
                /* @__PURE__ */ e.jsx(St, { name: C.authorName, size: 28 }),
                /* @__PURE__ */ e.jsxs("div", { className: "flex-1 min-w-0", children: [
                  /* @__PURE__ */ e.jsxs("div", { className: "flex items-baseline gap-2 flex-wrap", children: [
                    /* @__PURE__ */ e.jsx("span", { className: "text-[12px] font-bold text-text-primary", children: C.authorName }),
                    /* @__PURE__ */ e.jsx("span", { className: "font-mono text-[10px] text-text-tertiary", children: An(C.creationTime) })
                  ] }),
                  /* @__PURE__ */ e.jsx("p", { className: "mt-1 mb-0 text-[12.5px] leading-[1.6] text-text-secondary whitespace-pre-wrap", children: C.text })
                ] })
              ] }, C.id))
            ] }),
            b === "files" && /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col gap-2.5", children: [
              /* @__PURE__ */ e.jsx(
                "input",
                {
                  ref: c,
                  type: "file",
                  className: "hidden",
                  onChange: (C) => {
                    var V;
                    const Y = (V = C.target.files) == null ? void 0 : V[0];
                    C.target.value = "", Y && u.upload(Y).catch((v) => F(v, "Dosya yüklenemedi."));
                  }
                }
              ),
              /* @__PURE__ */ e.jsxs(
                "button",
                {
                  type: "button",
                  onClick: () => {
                    var C;
                    return (C = c.current) == null ? void 0 : C.click();
                  },
                  disabled: u.isUploading,
                  className: "flex flex-col items-center justify-center gap-[7px] p-6 rounded-[13px] border-2 border-dashed border-strong bg-surface-base cursor-pointer hover:border-focus hover:bg-primary-subtle disabled:opacity-60",
                  children: [
                    /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${u.isUploading ? "fa-circle-notch fa-spin" : "fa-cloud-arrow-up"} text-xl text-text-tertiary` }),
                    /* @__PURE__ */ e.jsx("span", { className: "text-[12.5px] font-bold text-text-primary", children: u.isUploading ? "Yükleniyor…" : "Dosya ekle" })
                  ]
                }
              ),
              _.map((C) => {
                const Y = In(C.fileName);
                return /* @__PURE__ */ e.jsxs("div", { className: "flex items-center gap-[11px] px-3 py-[11px] rounded-xl border border-subtle bg-surface-base", children: [
                  /* @__PURE__ */ e.jsx("span", { className: `flex shrink-0 items-center justify-center h-[34px] w-[34px] rounded-[9px] ${Y.bg} ${Y.fg}`, children: /* @__PURE__ */ e.jsx("i", { className: `fa-solid ${Y.icon} text-[13px]` }) }),
                  /* @__PURE__ */ e.jsxs("div", { className: "flex-1 min-w-0", children: [
                    /* @__PURE__ */ e.jsx("div", { className: "text-[12.5px] font-bold text-text-primary truncate", children: C.fileName }),
                    /* @__PURE__ */ e.jsxs("div", { className: "font-mono text-[10.5px] text-text-tertiary", children: [
                      Fn(C.fileSize),
                      " · ",
                      C.uploaderName
                    ] })
                  ] }),
                  /* @__PURE__ */ e.jsx(
                    "a",
                    {
                      href: C.downloadUrl,
                      title: "İndir",
                      className: "flex shrink-0 items-center justify-center h-[26px] w-[26px] rounded-[7px] text-text-tertiary hover:bg-primary-subtle hover:text-primary",
                      children: /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-download text-[11px]" })
                    }
                  ),
                  /* @__PURE__ */ e.jsx(
                    "button",
                    {
                      type: "button",
                      title: "Sil",
                      onClick: () => u.remove(C.id).catch((V) => F(V, "Dosya silinemedi.")),
                      className: "flex shrink-0 items-center justify-center h-[26px] w-[26px] rounded-[7px] text-text-tertiary hover:bg-negative-subtle hover:text-negative cursor-pointer",
                      children: /* @__PURE__ */ e.jsx("i", { className: "fa-regular fa-trash-can text-[11px]" })
                    }
                  )
                ] }, C.id);
              })
            ] })
          ] }),
          /* @__PURE__ */ e.jsxs("div", { className: "flex items-center justify-between gap-3 px-5 py-3 border-t border-subtle bg-surface-base shrink-0", children: [
            /* @__PURE__ */ e.jsxs(
              "button",
              {
                type: "button",
                onClick: () => r == null ? void 0 : r(l.id),
                className: "flex items-center gap-2 h-[34px] px-3 rounded-[10px] border border-default bg-surface-base text-text-secondary text-[12.5px] font-semibold hover:bg-surface-hover hover:text-text-primary cursor-pointer",
                children: [
                  /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-up-right-from-square text-[10px]" }),
                  "Tam detayda aç"
                ]
              }
            ),
            /* @__PURE__ */ e.jsx(
              "button",
              {
                type: "button",
                onClick: a,
                className: "h-[34px] px-[18px] rounded-[10px] bg-primary text-white text-[12.5px] font-bold cursor-pointer hover:bg-primary-hover",
                children: "Tamam"
              }
            )
          ] })
        ]
      }
    )
  ] });
}
const Wa = "apya.taskDetail.tabOrder", Kn = "taskdetail";
function va() {
  try {
    const t = localStorage.getItem(Wa);
    if (!t) return [];
    const s = JSON.parse(t);
    return Array.isArray(s) ? s.filter((a) => typeof a == "string") : [];
  } catch {
    return [];
  }
}
function Mn(t) {
  try {
    localStorage.setItem(Wa, JSON.stringify(t));
  } catch {
  }
}
function ja() {
  const t = document.querySelector("[data-tab-order]"), s = t == null ? void 0 : t.getAttribute("data-tab-order");
  if (!s) return null;
  try {
    const a = JSON.parse(s);
    return Array.isArray(a) ? a.map((r) => r == null ? void 0 : r.kind).filter((r) => typeof r == "string") : null;
  } catch {
    return null;
  }
}
function Na(t) {
  try {
    const s = (document.cookie.match(/XSRF-TOKEN=([^;]+)/) || [])[1];
    fetch("/api/app/shell/set-board-tabs", {
      method: "POST",
      credentials: "same-origin",
      headers: {
        "Content-Type": "application/json",
        RequestVerificationToken: s ? decodeURIComponent(s) : ""
      },
      body: JSON.stringify({
        scope: Kn,
        tabs: t.map((a) => ({ kind: a, ref: "", title: "" }))
      })
    }).catch(() => {
    });
  } catch {
  }
}
function Rn(t) {
  const [s, a] = p.useState(() => ja() ?? va()), [r, o] = p.useState(null);
  p.useEffect(() => {
    if (ja() === null) {
      const u = va();
      u.length && Na(u);
    }
  }, []);
  const i = p.useMemo(() => {
    const u = new Map(t.map((f) => [f.code, f])), b = [];
    for (const f of s) {
      const x = u.get(f);
      x && (b.push(x), u.delete(f));
    }
    for (const f of t)
      u.has(f.code) && b.push(f);
    return b;
  }, [t, s]), n = p.useCallback((u) => {
    a((b) => {
      const f = r;
      if (!f || f === u) return b;
      const x = b.length ? b.slice() : i.map((j) => j.code), h = x.indexOf(f), m = x.indexOf(u);
      return h === -1 || m === -1 ? b : (x.splice(h, 1), x.splice(m, 0, f), x);
    });
  }, [r, i]), l = p.useCallback((u) => o(u), []), d = p.useCallback(() => {
    o(null), a((u) => {
      const b = u.length ? u : i.map((f) => f.code);
      return Mn(b), Na(b), b;
    });
  }, [i]);
  return { orderedTabs: i, draggingCode: r, handleDragStart: l, handleDragEnd: d, reorderTo: n };
}
function qn(t) {
  const s = p.useRef(null);
  p.useEffect(() => {
    if (!(!t || typeof document > "u")) {
      if (s.current === null) {
        const a = document.title.lastIndexOf(" | ");
        s.current = a >= 0 ? document.title.slice(a) : "";
      }
      document.title = t + s.current;
    }
  }, [t]);
}
function Gn() {
  const [t, s] = p.useState(0), a = p.useRef(null), r = p.useCallback((o) => {
    var i;
    (i = a.current) == null || i.disconnect(), a.current = null, o && (s(o.getBoundingClientRect().width), !(typeof ResizeObserver > "u") && (a.current = new ResizeObserver((n) => {
      for (const l of n) s(l.contentRect.width);
    }), a.current.observe(o)));
  }, []);
  return p.useEffect(() => () => {
    var o;
    return (o = a.current) == null ? void 0 : o.disconnect();
  }, []), [r, t];
}
const Yn = 780;
function _n(t) {
  return t > 0 && t < Yn;
}
function Un() {
  var s, a, r;
  const t = (r = (a = (s = window == null ? void 0 : window.apya) == null ? void 0 : s.platform) == null ? void 0 : a.tasks) == null ? void 0 : r.task;
  return t ? Promise.resolve(t.getProjectsLookup()) : Promise.reject(new Error("ABP görev servisi yüklenmedi."));
}
function Vn() {
  const t = H({
    queryKey: ["task-detail", "projects-lookup"],
    queryFn: Un,
    staleTime: 3e5,
    retry: !1
  }), s = t.data ?? [], a = On(s), r = new Map(s.map((o) => [o.id, o.name]));
  return { options: a, nameById: r, isLoading: t.isLoading };
}
function On(t) {
  const s = /* @__PURE__ */ new Map();
  return t.forEach((a) => s.set(a.name, (s.get(a.name) ?? 0) + 1)), t.map((a) => ({
    value: a.id,
    label: s.get(a.name) > 1 && a.code ? `${a.name} · ${a.code}` : a.name
  }));
}
function Qn(t) {
  var a, r, o;
  const s = (o = (r = (a = window == null ? void 0 : window.apya) == null ? void 0 : a.platform) == null ? void 0 : r.projects) == null ? void 0 : o.boardColumn;
  return s ? Promise.resolve(s.getListByProject(t, { abpHandleError: !1 })) : Promise.resolve([]);
}
function Hn(t) {
  const s = H({
    queryKey: ["task-detail", "board-columns", t],
    queryFn: () => Qn(t),
    enabled: !!t,
    staleTime: 6e4,
    retry: !1,
    /* Kolonlar panoda her an yeniden adlandırılıp eklenebilir — kalıcı önbellekten
       bayat seçenek gelmesin. */
    meta: { persist: !1 }
  });
  return t ? s.data ?? [] : [];
}
const wa = "apya.taskDetail.fullscreen", ue = {
  ok: (t) => {
    var s, a, r;
    return (r = (a = (s = window == null ? void 0 : window.abp) == null ? void 0 : s.notify) == null ? void 0 : a.success) == null ? void 0 : r.call(a, t);
  },
  info: (t) => {
    var s, a, r;
    return (r = (a = (s = window == null ? void 0 : window.abp) == null ? void 0 : s.notify) == null ? void 0 : a.info) == null ? void 0 : r.call(a, t);
  },
  err: (t) => {
    var s, a, r;
    return (r = (a = (s = window == null ? void 0 : window.abp) == null ? void 0 : s.notify) == null ? void 0 : a.error) == null ? void 0 : r.call(a, t);
  }
};
function Wn(t) {
  return t.toLocaleUpperCase("tr-TR").replace(/[^A-Z0-9]+/g, "-").replace(/^-|-$/g, "").slice(0, 40) || `PRJ-${Date.now().toString().slice(-6)}`;
}
function ka() {
  var a;
  const t = (a = window == null ? void 0 : window.abp) == null ? void 0 : a.currentUser;
  return [t == null ? void 0 : t.name, t == null ? void 0 : t.surName].filter((r) => r && String(r).trim()).join(" ").trim() || (t == null ? void 0 : t.userName) || "Ben";
}
function Ja({ taskId: t, presentation: s = "modal", onClose: a, switchToTask: r }) {
  const [o, i] = p.useState(t), { data: n, isPending: l, isError: d, error: u, refetch: b } = Rt(o), f = ie(), x = $a(), h = za(n), m = La(), j = Vn(), y = Hn(
    n != null && n.projectId && h.values.projectId === n.projectId ? n.projectId : null
  ), N = Ka(o), c = Yt(o), [g, T] = p.useState("general"), [$, M] = p.useState(!1), [se, I] = p.useState(!1), [O, R] = p.useState(!1), [z, q] = p.useState(null), [U, _] = p.useState(null), [G, Q] = p.useState(!1), [Z, P] = p.useState(!1), [L, J] = p.useState(() => {
    try {
      return localStorage.getItem(wa) === "true";
    } catch {
      return !1;
    }
  });
  Fa(s === "page" ? null : o), qn(s === "page" ? n == null ? void 0 : n.title : null);
  const [me, de] = Gn(), te = _n(de), [oe, D] = p.useState(null);
  n != null && n.id && n.id !== oe && (D(n.id), Q(!!n.isFavorite), P(!!n.isWatched)), p.useEffect(() => {
    h.isDirty ? x.markDirty() : x.markClean();
  }), p.useEffect(() => {
    const w = f.getQueryCache().subscribe((A) => {
      var le;
      A.type === "updated" && ((le = A.action) == null ? void 0 : le.type) === "invalidate" && !Fs(A.query.queryKey) && W.markChanged();
    }), S = f.getMutationCache().subscribe((A) => {
      A.type === "added" && W.markChanged();
    });
    return () => {
      w(), S();
    };
  }, [f]);
  const X = p.useCallback(() => {
    Gt(), a == null || a();
  }, [a]), B = p.useCallback(() => {
    $ || (R(!1), x.requestClose(X));
  }, [x, X, $]), ce = (w) => {
    R(!1), x.requestClose(() => (r ?? i)(w));
  }, C = p.useCallback(() => {
    J((w) => {
      const S = !w;
      try {
        localStorage.setItem(wa, String(S));
      } catch {
      }
      return S;
    });
  }, []), Y = p.useMemo(
    () => Va(N.assignedCodes),
    [N.assignedCodes]
  ), V = Rn(Y), v = p.useMemo(
    () => Oa(N.assignedCodes),
    [N.assignedCodes]
  ), k = (w, S) => {
    if (S) {
      T(w);
      return;
    }
    ds(w);
  }, E = p.useMemo(() => {
    var w, S, A, le, pe;
    return {
      subtasks: ((w = n == null ? void 0 : n.subTasks) == null ? void 0 : w.length) ?? 0,
      files: ((S = n == null ? void 0 : n.attachments) == null ? void 0 : S.length) ?? 0,
      dependencies: ((A = n == null ? void 0 : n.predecessorIds) == null ? void 0 : A.length) ?? 0,
      comments: ((le = n == null ? void 0 : n.comments) == null ? void 0 : le.length) ?? 0,
      checklist: ((pe = c.items) == null ? void 0 : pe.length) ?? 0
    };
  }, [n, c.items]), K = at.find((w) => w.code === g), ee = c.items ?? [], ve = ee.filter((w) => w.isDone).length, st = ee.length ? Math.round(ve / ee.length * 100) : 0, Ye = p.useRef(null), [Le, Xa] = p.useState(0), Ut = () => h.validate() ? !0 : (ue.err(xe("Tasks:Detail:Validation:Summary", "Kaydedilemedi: işaretli alanları düzeltin.")), Xa((w) => w + 1), !1);
  p.useEffect(() => {
    var S, A;
    if (!Le) return;
    const w = (S = Ye.current) == null ? void 0 : S.querySelector('[aria-invalid="true"]');
    w == null || w.focus(), (A = w == null ? void 0 : w.scrollIntoView) == null || A.call(w, { block: "nearest" });
  }, [Le]);
  const rt = p.useCallback(async () => {
    if (!Ut()) return !1;
    M(!0);
    try {
      const w = h.values, S = await Promise.resolve(window.apya.platform.tasks.task.update(o, h.toUpdateDto()));
      await f.invalidateQueries({ queryKey: ["task-detail", o] });
      const A = f.getQueryState(["task-detail", o]);
      return h.commitSaved(w, (A == null ? void 0 : A.status) === "success" ? A.data : S), W.emitResult(), I(!0), setTimeout(() => I(!1), 2e3), ue.ok("Görev başarıyla güncellendi."), !0;
    } catch (w) {
      return F(w, "Kaydedilemedi."), !1;
    } finally {
      M(!1);
    }
  }, [o, h, f]), es = () => {
    R(!1), x.resolvePendingClose("stay");
  }, ts = () => {
    R(!1), h.reset(), x.resolvePendingClose("discard");
  }, as = async () => {
    if (R(!1), !Ut()) {
      x.resolvePendingClose("stay");
      return;
    }
    await rt() ? x.resolvePendingClose("saved") : R(!0);
  };
  p.useEffect(() => {
    const w = (S) => {
      if ((S.ctrlKey || S.metaKey) && S.key.toLowerCase() === "s") {
        S.preventDefault(), h.isDirty && !$ && !x.pendingClose && rt();
        return;
      }
      S.key === "Escape" && z && (S.stopPropagation(), q(null));
    };
    return window.addEventListener("keydown", w), () => window.removeEventListener("keydown", w);
  }, [rt, h.isDirty, $, z, x.pendingClose]);
  const Se = () => {
    var w, S, A;
    return (A = (S = (w = window == null ? void 0 : window.apya) == null ? void 0 : w.platform) == null ? void 0 : S.tasks) == null ? void 0 : A.task;
  }, ss = async () => {
    var S;
    const w = !G;
    Q(w), W.markChanged();
    try {
      await Promise.resolve((S = Se()) == null ? void 0 : S.toggleFavorite(o));
    } catch (A) {
      Q(!w), F(A, "Favori güncellenemedi.");
    }
  }, rs = () => {
    if (!o) return;
    const w = document.createElement("a");
    w.href = `/Tasks/Detail/${o}?handler=Pdf`, w.rel = "noopener", document.body.appendChild(w), w.click(), w.remove();
  }, ns = async () => {
    var S;
    const w = !Z;
    P(w), W.markChanged();
    try {
      await Promise.resolve((S = Se()) == null ? void 0 : S.toggleWatch(o)), ue.info(w ? "Görev takip ediliyor." : "Takip bırakıldı.");
    } catch (A) {
      P(!w), F(A, "Takip durumu güncellenemedi.");
    }
  }, is = async () => {
    var w, S;
    W.markChanged();
    try {
      const A = await Promise.resolve((w = Se()) == null ? void 0 : w.transfer(o, {
        mode: 2,
        // Copy
        targetProjectIds: n != null && n.projectId ? [n.projectId] : [],
        include: { subtasks: !0, checklist: !0, comments: !1, files: !0, keepAssignee: !0, keepLinks: !0, shiftDates: !1 }
      }));
      await f.invalidateQueries({ queryKey: ["task-detail"] }), ue.ok("Görev çoğaltıldı.");
      const le = (S = A == null ? void 0 : A.createdTaskIds) == null ? void 0 : S[0];
      le && ce(le);
    } catch (A) {
      F(A, "Görev çoğaltılamadı.");
    }
  }, ls = async (w, S, A, le) => {
    var pe, fe;
    W.markChanged();
    try {
      await Promise.resolve(le ? le() : (pe = Se()) == null ? void 0 : pe.updateStatus(o, w)), await f.invalidateQueries({ queryKey: ["task-detail", o] }), h.setField("status", w), h.setField(
        "boardColumnId",
        ((fe = f.getQueryData(["task-detail", o])) == null ? void 0 : fe.boardColumnId) ?? null
      ), ue.info(S);
    } catch (je) {
      F(je, A);
    }
  }, os = async () => {
    let w = null;
    if (window.Swal) {
      const S = await window.Swal.fire({
        title: "Görev iptal edilsin mi?",
        input: "text",
        inputLabel: "İptal nedeni",
        inputAttributes: { maxlength: 256 },
        inputValidator: (A) => (A || "").trim() ? void 0 : "İptal nedeni yazılmalı.",
        showCancelButton: !0,
        confirmButtonText: "İptal et",
        cancelButtonText: "Vazgeç"
      });
      if (!S.isConfirmed) return;
      w = (S.value || "").trim();
    }
    await ls(
      0,
      "Görev iptal edildi.",
      "Görev iptal edilemedi.",
      () => {
        var S;
        return (S = Se()) == null ? void 0 : S.cancel(o, w);
      }
    );
  }, cs = async () => {
    var w;
    if (window.confirm("Bu görev ve tüm alt görevleri kalıcı olarak silinecek. Devam edilsin mi?")) {
      W.markChanged();
      try {
        await Promise.resolve((w = Se()) == null ? void 0 : w.delete(o)), ue.info("Görev silindi."), x.markClean(), X();
      } catch (S) {
        F(S, "Görev silinemedi.");
      }
    }
  }, ds = async (w) => {
    try {
      await N.addFeature(w), T(w), ue.ok("Özellik başarıyla eklendi.");
    } catch (S) {
      F(S, "Özellik eklenemedi.");
    }
  }, Vt = async (w) => {
    try {
      await N.removeFeature(w), T("general"), ue.info("Özellik görevden kaldırıldı.");
    } catch (S) {
      F(S, "Özellik kaldırılamadı.");
    }
  }, xs = async (w) => {
    var le, pe, fe, je, $e, nt, Ue;
    const S = ((je = (fe = (pe = (le = window == null ? void 0 : window.apya) == null ? void 0 : le.platform) == null ? void 0 : pe.application) == null ? void 0 : fe.projects) == null ? void 0 : je.project) ?? ((Ue = (nt = ($e = window == null ? void 0 : window.apya) == null ? void 0 : $e.platform) == null ? void 0 : nt.projects) == null ? void 0 : Ue.project);
    if (!(S != null && S.create)) throw new Error("Proje servisi yüklenmedi.");
    const A = await Promise.resolve(S.create({
      name: w,
      code: Wn(w),
      currency: "TRY"
    }));
    return await f.invalidateQueries({ queryKey: ["task-detail", "projects-lookup"] }), ue.ok(`“${w}” projesi oluşturuldu.`), (A == null ? void 0 : A.id) ?? A;
  }, us = async ({ mode: w, targetProjectIds: S, include: A }) => {
    var le, pe;
    W.markChanged();
    try {
      const fe = await Promise.resolve((le = Se()) == null ? void 0 : le.transfer(o, {
        mode: w === "move" ? 1 : 2,
        targetProjectIds: S,
        include: A
      }));
      await f.invalidateQueries({ queryKey: ["task-detail", o] }), w === "move" && h.setField("projectId", S[0]);
      const je = S.map((nt) => {
        var Ue;
        return (Ue = j.options.find((hs) => hs.value === nt)) == null ? void 0 : Ue.label;
      }).filter(Boolean), $e = ((pe = fe == null ? void 0 : fe.createdTaskIds) == null ? void 0 : pe.length) ?? 0;
      ue.ok(w === "move" ? $e ? `“${je[0]}” projesine taşındı, ${$e} projeye kopyalandı.` : `Görev “${je[0]}” projesine taşındı.` : $e > 1 ? `${$e} projeye kopyalandı.` : `Kopya “${je[0]}” projesinde oluşturuldu.`), q(null);
    } catch (fe) {
      F(fe, "Transfer tamamlanamadı.");
    }
  }, { canEdit: he, canChangeStatus: ms, canDelete: ps } = Ze(n), fs = g === "general" ? /* @__PURE__ */ e.jsxs("div", { ref: me, className: te ? "grid gap-5 grid-cols-[minmax(0,1fr)]" : "h-full min-h-0", children: [
    /* @__PURE__ */ e.jsx(
      Nn,
      {
        task: n,
        onFieldChange: h.setField,
        descriptionValue: h.values.description,
        checklist: c,
        readOnly: !he,
        currentUserName: ka(),
        twoColumn: !te,
        details: te ? null : /* @__PURE__ */ e.jsx(pa, { task: n, nameById: m.nameById, compact: !0 })
      }
    ),
    te && /* @__PURE__ */ e.jsx("div", { className: "w-full grid grid-cols-[repeat(auto-fit,minmax(280px,1fr))] gap-3.5", children: /* @__PURE__ */ e.jsx(pa, { task: n, nameById: m.nameById }) })
  ] }) : Dn(g) ? /* @__PURE__ */ e.jsx(
    ya,
    {
      code: g,
      onRemoveFeature: Vt,
      pickerEntries: v,
      onPickFeature: k,
      canRemove: he && !(K != null && K.isCore),
      canAdd: he
    }
  ) : /* @__PURE__ */ e.jsx(p.Suspense, { fallback: /* @__PURE__ */ e.jsx(Ce, { className: "h-48 w-full" }), children: K != null && K.component ? /* @__PURE__ */ e.jsx(
    K.component,
    {
      taskId: o,
      task: n,
      form: h,
      nameById: m.nameById,
      onOpenSubtask: _,
      readOnly: !he
    }
  ) : /* @__PURE__ */ e.jsx(
    ya,
    {
      code: g,
      onRemoveFeature: Vt,
      pickerEntries: v,
      onPickFeature: k,
      canRemove: he && !(K != null && K.isCore),
      canAdd: he
    }
  ) }), _e = d && ((u == null ? void 0 : u.status) === 404 || (u == null ? void 0 : u.status) === 403) ? u.status : null, Ot = l ? /* @__PURE__ */ e.jsxs("div", { className: "p-8 space-y-4", children: [
    /* @__PURE__ */ e.jsx(Ce, { className: "h-8 w-1/3" }),
    /* @__PURE__ */ e.jsx(Ce, { className: "h-20 w-full" }),
    /* @__PURE__ */ e.jsx(Ce, { className: "h-64 w-full" })
  ] }) : _e ? /* @__PURE__ */ e.jsx(
    bs,
    {
      variant: _e === 404 ? "error" : "locked",
      icon: _e === 404 ? /* @__PURE__ */ e.jsx("i", { className: "fa fa-magnifying-glass" }) : void 0,
      title: _e === 404 ? xe("Tasks:Detail:NotFound:Title", "Bu görev bulunamadı") : xe("Tasks:Detail:Forbidden:Title", "Bu görevi görüntüleyemezsiniz"),
      description: _e === 404 ? xe("Tasks:Detail:NotFound:Body", "Görev silinmiş ya da bağlantı eskimiş olabilir.") : ys(u),
      action: s === "page" ? /* @__PURE__ */ e.jsx(re, { asChild: !0, size: "sm", children: /* @__PURE__ */ e.jsxs("a", { href: "/Tasks", children: [
        /* @__PURE__ */ e.jsx("i", { className: "fa fa-arrow-left", "aria-hidden": "true" }),
        xe("Tasks:Detail:BackToList", "Görevlere dön")
      ] }) }) : /* @__PURE__ */ e.jsx(re, { variant: "secondary", size: "sm", onClick: B, children: xe("Common:Close", "Kapat") })
    }
  ) : d && !n ? (
    /* Yalnız İLK yükleme hatası. Görev ekrandayken düşen tazeleme (odak dönüşü, kayıt sonrası
       yeniden çekme; oturum düşünce 401) formu sökmez: yazılanlar görünür kalır, sonraki
       başarılı tazeleme forma işlenir (useTaskForm rebase). */
    /* @__PURE__ */ e.jsxs("div", { className: "p-12 text-center flex flex-col items-center gap-3", children: [
      /* @__PURE__ */ e.jsx("i", { className: "fa-solid fa-triangle-exclamation text-3xl text-warning" }),
      /* @__PURE__ */ e.jsx("p", { className: "text-text-secondary font-medium", children: "Görev detayları yüklenemedi." }),
      /* @__PURE__ */ e.jsx(gs, { onRetry: b })
    ] })
  ) : /* @__PURE__ */ e.jsxs("div", { ref: Ye, className: "flex flex-col flex-1 min-h-0 bg-surface-base", children: [
    /* @__PURE__ */ e.jsx(
      hn,
      {
        task: n,
        presentation: s,
        onClose: B,
        isFullscreen: L,
        onToggleFullscreen: C,
        onFieldChange: h.setField,
        statusValue: h.values.status,
        boardColumns: y,
        boardColumnValue: h.values.boardColumnId,
        titleValue: n == null ? void 0 : n.title,
        titleError: h.errors.title,
        isPrivateValue: h.values.isPrivate,
        isFavorite: G,
        onToggleFavorite: ss,
        isWatched: Z,
        onToggleWatch: ns,
        onDuplicate: is,
        onCancelTask: os,
        onDelete: cs,
        onOpenTransfer: (w) => q({ mode: w }),
        onExportPdf: rs,
        canEdit: he,
        canChangeStatus: ms,
        canDelete: ps
      }
    ),
    /* @__PURE__ */ e.jsxs("div", { className: "flex-1 min-h-0 flex flex-col overflow-y-auto custom-scrollbar", children: [
      /* @__PURE__ */ e.jsx(
        bn,
        {
          task: n,
          assigneeOptions: ne("Platform.Tasks.Assign") ? m.options : m.options.filter((w) => {
            var S, A;
            return w.value === ((A = (S = window == null ? void 0 : window.abp) == null ? void 0 : S.currentUser) == null ? void 0 : A.id) || w.value === (n == null ? void 0 : n.assigneeId);
          }),
          projectOptions: j.options,
          onFieldChange: h.setField,
          statusValue: h.values.status,
          priorityValue: h.values.priority,
          assigneeValue: h.values.assigneeId,
          projectValue: h.values.projectId,
          dueDateValue: h.values.dueDate,
          startDateValue: h.values.startDate,
          startDateError: h.errors.startDate,
          dueDateError: h.errors.dueDate,
          tagsValue: h.values.tagNames,
          progressPercent: st,
          progressNote: `${ve}/${ee.length} madde`,
          onOpenTransfer: (w) => q({ mode: w }),
          readOnly: !he
        }
      ),
      /* @__PURE__ */ e.jsxs("div", { className: "flex flex-1 min-h-[380px] items-stretch min-w-0", children: [
        s === "page" && /* @__PURE__ */ e.jsx(
          vn,
          {
            activeTab: g,
            onTabChange: T,
            orderedTabs: V.orderedTabs,
            draggingCode: V.draggingCode,
            onDragStart: V.handleDragStart,
            onDragEnd: V.handleDragEnd,
            onReorderTo: V.reorderTo,
            onReorderDrop: () => ue.info("Sekme sırası güncellendi."),
            pickerEntries: v,
            onPickFeature: k,
            counts: E,
            canAdd: he
          }
        ),
        /* @__PURE__ */ e.jsxs("div", { className: "flex flex-col min-w-0 min-h-0 flex-1", children: [
          /* @__PURE__ */ e.jsx("div", { className: s === "page" ? "gte-861:hidden" : "", children: /* @__PURE__ */ e.jsx(
            gn,
            {
              activeTab: g,
              onTabChange: T,
              orderedTabs: V.orderedTabs,
              draggingCode: V.draggingCode,
              onDragStart: V.handleDragStart,
              onDragEnd: V.handleDragEnd,
              onReorderTo: V.reorderTo,
              onReorderDrop: () => ue.info("Sekme sırası güncellendi."),
              pickerEntries: v,
              onPickFeature: k,
              counts: E,
              isDirty: h.isDirty,
              canAdd: he
            }
          ) }),
          /* @__PURE__ */ e.jsx("div", { className: "flex-1 min-h-0 overflow-y-auto custom-scrollbar px-6 py-4 lt-860:px-4 bg-surface-raised", children: fs })
        ] })
      ] })
    ] }),
    /* @__PURE__ */ e.jsx(
      wn,
      {
        lastSavedAt: n == null ? void 0 : n.lastModificationTime,
        isDirty: h.isDirty,
        isSaving: $,
        justSaved: se,
        onCancel: B,
        onSave: rt,
        sticky: s === "page"
      }
    )
  ] }), Qt = /* @__PURE__ */ e.jsxs(e.Fragment, { children: [
    /* @__PURE__ */ e.jsx(
      En,
      {
        open: !!z,
        mode: (z == null ? void 0 : z.mode) ?? "move",
        onClose: () => q(null),
        onConfirm: us,
        projectOptions: j.options,
        currentProjectId: h.values.projectId,
        counts: E,
        onCreateProject: xs
      }
    ),
    U && /* @__PURE__ */ e.jsx(
      Ln,
      {
        subtaskId: U,
        parentCode: n == null ? void 0 : n.code,
        onClose: () => _(null),
        onOpenFull: (w) => {
          _(null), ce(w);
        },
        onDeleted: () => f.invalidateQueries({ queryKey: ["task-detail", o] }),
        currentUserName: ka()
      }
    ),
    /* @__PURE__ */ e.jsx(
      Kt,
      {
        open: x.pendingClose,
        isSaving: $,
        errorText: O ? xe("Common:Unsaved:SaveFailed", "Kaydedilemedi. Düzenlemeye dönebilir ya da değişiklikleri atabilirsiniz.") : void 0,
        onStay: es,
        onDiscard: ts,
        onSave: as
      }
    )
  ] });
  return s === "page" ? /* @__PURE__ */ e.jsxs(e.Fragment, { children: [
    /* @__PURE__ */ e.jsx("div", { className: "flex flex-col w-full min-h-[calc(100vh-54px)] border-y border-subtle bg-surface-base", children: Ot }),
    Qt
  ] }) : /* @__PURE__ */ e.jsxs(e.Fragment, { children: [
    /* @__PURE__ */ e.jsx(zt, { open: !0, onOpenChange: (w) => {
      w || B();
    }, children: /* @__PURE__ */ e.jsx(
      Lt,
      {
        title: n != null && n.title ? `Görev Detayı: ${n.title}` : "Görev Detayı",
        fullscreen: L,
        className: L ? "p-0 rounded-xl border border-default shadow-xl short:h-[100svh]" : "w-[min(96vw,1180px)] h-[min(calc(100svh-24px),1000px)] max-w-none p-0 rounded-[18px] border border-default shadow-xl short:h-[100svh]",
        onInteractOutside: (w) => {
          var S, A;
          w.preventDefault(), !(z || U || x.pendingClose) && ((A = (S = w.target) == null ? void 0 : S.closest) != null && A.call(S, "[data-apya-overlay]") || B());
        },
        onEscapeKeyDown: (w) => {
          if (z || U) {
            w.preventDefault();
            return;
          }
          if (document.querySelector(".modal.show")) {
            w.preventDefault();
            return;
          }
          w.preventDefault(), B();
        },
        children: Ot
      }
    ) }),
    Qt
  ] });
}
function Jn(t) {
  window.location.assign("/Tasks/Detail/" + encodeURIComponent(t));
}
function Zn() {
  const t = p.useSyncExternalStore(
    W.subscribe,
    W.getSnapshot,
    () => null
  );
  return t ? /* @__PURE__ */ e.jsx(vs, { name: "task-detail", fallback: (s) => /* @__PURE__ */ e.jsx(Xn, { ...s }), children: /* @__PURE__ */ e.jsx(ei, { taskId: t }) }) : null;
}
function Xn(t) {
  const s = () => {
    var a;
    Gt(), W.close(), (a = window.apya) != null && a.taskDetailV3Enabled ? W.emitResultIfChanged() : W.emitResult();
  };
  return /* @__PURE__ */ e.jsx(zt, { open: !0, onOpenChange: (a) => {
    a || s();
  }, children: /* @__PURE__ */ e.jsx(
    Lt,
    {
      title: xe("Common:SectionError:Title", "Bu bölüm gösterilemedi"),
      className: "w-full max-w-[480px] h-auto tablet:min-h-0 justify-center p-6",
      children: /* @__PURE__ */ e.jsx(js, { ...t, onClose: s })
    }
  ) });
}
function ei({ taskId: t }) {
  var s;
  return (s = window.apya) != null && s.taskDetailV3Enabled ? /* @__PURE__ */ e.jsx(ut, { children: /* @__PURE__ */ e.jsx(
    Ja,
    {
      taskId: t,
      presentation: "modal",
      onClose: () => {
        W.close(), W.emitResultIfChanged();
      }
    },
    t
  ) }) : /* @__PURE__ */ e.jsx(ut, { children: /* @__PURE__ */ e.jsx(
    Qa,
    {
      taskId: t,
      presentation: "modal",
      onClose: () => {
        W.close(), W.emitResult();
      }
    },
    t
  ) });
}
function Za() {
  var a;
  try {
    const r = new URLSearchParams(window.location.search).get("taskui");
    if (r === "v1" || r === "v2" || r === "v3") return r;
  } catch {
  }
  const t = document.getElementById("task-detail-island"), s = (a = t == null ? void 0 : t.dataset) == null ? void 0 : a.taskui;
  return s === "v1" || s === "v2" ? s : "v3";
}
function ti() {
  return Za() === "v2";
}
function ai() {
  return Za() === "v3";
}
window.apya = window.apya || {};
window.apya.taskDetailV3Enabled = ai();
window.apya.taskDetailV2Enabled = ti() && !window.apya.taskDetailV3Enabled;
const Ca = {
  open: (t) => {
    W.open(t);
  },
  close: () => W.close(),
  onResult: (t) => W.onResult(t)
};
typeof window.apya._taskDetailFlush == "function" ? window.apya._taskDetailFlush(Ca) : window.apya.taskDetail = Ca;
function Ta() {
  let t = document.getElementById("task-detail-island");
  if (t || (t = document.createElement("div"), t.id = "task-detail-island", document.body.appendChild(t)), t._reactRoot || (t._reactRoot = Da(t, "task-detail", /* @__PURE__ */ e.jsx(Zn, {}))), window.apya.taskDetailV2Enabled || window.apya.taskDetailV3Enabled) {
    const s = Ia();
    s && W.open(s);
  }
}
document.readyState === "loading" ? document.addEventListener("DOMContentLoaded", Ta) : Ta();
function si({ taskId: t }) {
  var a;
  const s = () => {
    window.history.length > 1 ? window.history.back() : window.location.href = "/Tasks";
  };
  return (a = window.apya) != null && a.taskDetailV3Enabled ? /* @__PURE__ */ e.jsx(ut, { children: /* @__PURE__ */ e.jsx(
    Ja,
    {
      taskId: t,
      presentation: "page",
      onClose: s,
      switchToTask: Jn
    }
  ) }) : /* @__PURE__ */ e.jsx(ut, { children: /* @__PURE__ */ e.jsx(
    Qa,
    {
      taskId: t,
      presentation: "page",
      onClose: s
    }
  ) });
}
const $t = document.getElementById("task-detail-page-island");
if ($t) {
  const t = $t.getAttribute("data-task-id");
  t && Da($t, "task-detail-page", /* @__PURE__ */ e.jsx(si, { taskId: t }));
}
