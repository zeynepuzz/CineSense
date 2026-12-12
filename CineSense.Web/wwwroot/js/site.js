// UI-04: "Spoiler'ı göster" butonu bulanık metni açar
document.addEventListener("click", function (e) {
    const btn = e.target.closest(".spoiler-btn");
    if (!btn) return;
    const text = btn.parentElement.querySelector(".spoiler");
    text.classList.add("revealed");
    btn.remove();
});

// FG-24: SignalR ile gerçek zamanlı bildirim
// Sunucu "notify" mesajı gönderdiğinde sayfa yenilenmeden zil sayısı güncellenir ve köşede bildirim çıkar.
if (window.signalR) {
    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/notifications")
        .withAutomaticReconnect()
        .build();

    connection.on("notify", function (message, link, unreadCount) {
        const badge = document.getElementById("notif-count");
        if (badge) {
            badge.textContent = unreadCount;
            badge.classList.toggle("d-none", unreadCount === 0);
        }
        showToast(message, link);
    });

    connection.start().catch(function (err) { console.error(err); });
}

function showToast(message, link) {
    const area = document.getElementById("toast-area");
    const toast = document.createElement("div");
    toast.className = "toast align-items-center text-bg-dark border-0";
    toast.setAttribute("role", "alert");

    const wrapper = document.createElement("div");
    wrapper.className = "d-flex";
    const body = document.createElement("div");
    body.className = "toast-body";
    // textContent kullanılır: mesaj HTML olarak yorumlanmaz (XSS koruması)
    body.textContent = "🔔 " + message;
    if (link) {
        body.style.cursor = "pointer";
        body.addEventListener("click", function () { window.location.href = link; });
    }
    const close = document.createElement("button");
    close.type = "button";
    close.className = "btn-close btn-close-white me-2 m-auto";
    close.setAttribute("data-bs-dismiss", "toast");

    wrapper.appendChild(body);
    wrapper.appendChild(close);
    toast.appendChild(wrapper);
    area.appendChild(toast);
    new bootstrap.Toast(toast, { delay: 6000 }).show();
}
