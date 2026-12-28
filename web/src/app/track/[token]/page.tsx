"use client";

import { useEffect, useState } from "react";

const API = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5080";
type Status = { orderNumber: string; status: string; sellerMessage?: string | null; updatedAt: string };

export default function TrackOrder({ params }: { params: Promise<{ token: string }> }) {
  const [token, setToken] = useState("");
  const [order, setOrder] = useState<Status | null>(null);
  const [error, setError] = useState("");

  useEffect(() => { params.then(p => setToken(p.token)); }, [params]);
  useEffect(() => {
    if (!token) return;
    fetch(`${API}/api/orders/track/${encodeURIComponent(token)}`)
      .then(async r => { if (!r.ok) throw new Error("لینک پیگیری معتبر نیست."); return r.json(); })
      .then(setOrder).catch(e => setError(e.message));
  }, [token]);

  return <main className="page"><div className="shell"><header className="brand"><h1>LinaKids</h1><p>پیگیری سفارش</p></header><section className="card"><h2>وضعیت سفارش</h2>{error && <p className="error">{error}</p>}{order && <><p><strong>{order.orderNumber}</strong></p><p>وضعیت: {statusFa(order.status)}</p>{order.sellerMessage && <div className="success">{order.sellerMessage}</div>}<p className="note">آخرین بروزرسانی: {new Date(order.updatedAt).toLocaleString("fa-IR")}</p></>}</section></div></main>;
}

function statusFa(status: string) {
  const map: Record<string, string> = { PendingReview: "در انتظار بررسی پرداخت", PaymentApproved: "پرداخت تأیید شد", PaymentRejected: "پرداخت تأیید نشد", Processing: "در حال آماده‌سازی", Shipped: "ارسال شد", Completed: "تکمیل شد" };
  return map[status] ?? status;
}
