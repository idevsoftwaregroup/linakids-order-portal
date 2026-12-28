"use client";

import { useEffect, useState } from "react";

const API = process.env.NEXT_PUBLIC_API_URL ?? (process.env.NODE_ENV === "development" ? "http://localhost:5080" : "");
type Status = { orderNumber: string; status: string; sellerMessage?: string | null; updatedAt: string };

export default function TrackOrder() {
  const [token, setToken] = useState("");
  const [order, setOrder] = useState<Status | null>(null);
  const [error, setError] = useState("");
  const [refreshKey, setRefreshKey] = useState(0);
  const [pushState, setPushState] = useState("idle");

  useEffect(() => {
    const value = new URLSearchParams(window.location.search).get("token") ?? "";
    setToken(value);
    if (!value) setError("لینک پیگیری معتبر نیست.");
  }, []);

  useEffect(() => {
    if (!token) return;
    let active = true;
    const load = () => {
      fetch(`${API}/api/orders/track/${encodeURIComponent(token)}`, { cache: "no-store" })
        .then(async r => { if (!r.ok) throw new Error("لینک پیگیری معتبر نیست."); return r.json(); })
        .then(data => { if (active) { setOrder(data); setError(""); } })
        .catch(e => { if (active) setError(e instanceof Error ? e.message : "دریافت وضعیت سفارش ناموفق بود."); });
    };
    load();
    const timer = window.setInterval(load, 30000);
    return () => { active = false; window.clearInterval(timer); };
  }, [token, refreshKey]);


  async function enablePush() {
    if (!token || !("serviceWorker" in navigator) || !("PushManager" in window) || !("Notification" in window)) {
      setPushState("unsupported");
      return;
    }
    setPushState("working");
    try {
      const keyResponse = await fetch(`${API}/api/push/public-key`, { cache: "no-store" });
      if (!keyResponse.ok) throw new Error("اعلان مرورگری هنوز روی سرور پیکربندی نشده است.");
      const { publicKey } = await keyResponse.json() as { publicKey: string };
      const permission = await Notification.requestPermission();
      if (permission !== "granted") throw new Error("اجازه ارسال اعلان داده نشد.");
      const registration = await navigator.serviceWorker.register("/sw.js");
      const subscription = await registration.pushManager.subscribe({
        userVisibleOnly: true,
        applicationServerKey: urlBase64ToUint8Array(publicKey)
      });
      const response = await fetch(`${API}/api/orders/track/${encodeURIComponent(token)}/push-subscription`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(subscription.toJSON())
      });
      if (!response.ok) throw new Error("ثبت اشتراک اعلان ناموفق بود.");
      setPushState("enabled");
    } catch (e) {
      setPushState("error");
      setError(e instanceof Error ? e.message : "فعال‌سازی اعلان ناموفق بود.");
    }
  }

  return <main className="page"><div className="shell"><header className="brand"><h1>LinaKids</h1><p>پیگیری سفارش</p></header><section className="card"><h2>وضعیت سفارش</h2>{error && <p className="error" role="alert">{error}</p>}{order && <div aria-live="polite"><p><strong>{order.orderNumber}</strong></p><p>وضعیت: {statusFa(order.status)}</p>{order.sellerMessage && <div className="success">{order.sellerMessage}</div>}<p className="note">آخرین بروزرسانی: {new Date(order.updatedAt).toLocaleString("fa-IR")}</p></div>}<div className="grid"><button className="primary" type="button" onClick={() => setRefreshKey(value => value + 1)}>به‌روزرسانی وضعیت</button><button className="primary" type="button" onClick={enablePush} disabled={pushState === "working" || pushState === "enabled"}>{pushState === "working" ? "در حال فعال‌سازی..." : pushState === "enabled" ? "اعلان‌ها فعال شدند" : "فعال‌سازی اعلان روی این دستگاه"}</button></div>{pushState === "unsupported" && <p className="note">این مرورگر از اعلان وب پشتیبانی نمی‌کند.</p>}<p className="note">وضعیت سفارش به‌صورت خودکار هر ۳۰ ثانیه به‌روزرسانی می‌شود.</p></section></div></main>;
}

function statusFa(status: string) {
  const map: Record<string, string> = { PendingReview: "در انتظار بررسی پرداخت", PaymentApproved: "پرداخت تأیید شد", PaymentRejected: "پرداخت تأیید نشد", Processing: "در حال آماده‌سازی", Shipped: "ارسال شد", Completed: "تکمیل شد" };
  return map[status] ?? status;
}

function urlBase64ToUint8Array(value: string) {
  const padding = "=".repeat((4 - value.length % 4) % 4);
  const base64 = (value + padding).replace(/-/g, "+").replace(/_/g, "/");
  const raw = window.atob(base64);
  return Uint8Array.from([...raw].map(character => character.charCodeAt(0)));
}
