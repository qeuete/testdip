// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
function getRequestVerificationToken() {
    const f = document.getElementById('__af');
    const input = f && f.querySelector('input[name="__RequestVerificationToken"]');
    return input ? input.value : null;
}

document.addEventListener('click', async (e) => {
    const btn = e.target.closest('.js-fav-toggle');
    if (!btn) return;

    e.preventDefault();
    e.stopPropagation();

    const productId = btn.dataset.productId;
    if (!productId) return;

    const form = new FormData();
    form.append('productId', productId);

    const token = getRequestVerificationToken();
    if (token) form.append('__RequestVerificationToken', token);

    let resp;
    try {
        resp = await fetch('/Favorites/Toggle', {
            method: 'POST',
            headers: { 'X-Requested-With': 'XMLHttpRequest' },
            body: form
        });
    } catch {
        alert('Сетевая ошибка при изменении избранного');
        return;
    }

    if (resp.status === 401) { window.location.href = '/Account/Authorization'; return; }
    if (!resp.ok) {
        const msg = await resp.text();
        alert(msg || 'Не удалось изменить избранное');
        return;
    }

    let data = null;
    const ct = resp.headers.get('content-type') || '';
    if (ct.includes('application/json')) {
        data = await resp.json().catch(() => null);
    } else {
        const text = await resp.text().catch(() => '');
        try { data = JSON.parse(text); } catch { data = null; }
    }

    const active = data && typeof data.inFavorites === 'boolean'
        ? data.inFavorites
        : !btn.classList.contains('active');

    btn.classList.toggle('active', active);
    btn.setAttribute('aria-pressed', active ? 'true' : 'false');
});

document.addEventListener('click', async (e) => {
    const btn = e.target.closest('.favorite-toggle');
    if (!btn) return;
    e.preventDefault();        
    e.stopPropagation();       

    const id = btn.dataset.id;
    const resp = await fetch('/Favorites/Toggle', {
        method: 'POST',
        headers: { 'X-Requested-With': 'XMLHttpRequest' },
        body: new URLSearchParams({ productId: id })
    });
    if (resp.status === 401) { window.location.href = '/Account/Authorization'; return; }
    const data = await resp.json();
    const active = !!data.inFavorites;
    btn.classList.toggle('active', active);
    btn.setAttribute('aria-pressed', active ? 'true' : 'false');
});

