(() => {
  // Actions that cannot be undone ask first (3.1.f): <form data-confirm="what will happen" data-yes="button text">
  const dlg = document.getElementById('confirm');
  let pending = null;
  document.addEventListener('submit', e => {
    const f = e.target;
    if (f.dataset.confirm && f !== pending) {
      e.preventDefault();
      pending = f;
      dlg.querySelector('#confirm-title').textContent = f.dataset.title || 'Are you sure?';
      dlg.querySelector('#confirm-text').textContent = f.dataset.confirm;
      dlg.querySelector('[data-yes]').textContent = f.dataset.yes || 'Confirm';
      dlg.showModal();
      return;
    }
    // After the form data is collected, so that a double click does not send it twice.
    if (f.method === 'post') setTimeout(() => f.querySelectorAll('button:not([type=button])').forEach(b => { b.disabled = true; }), 0);
  });
  dlg.querySelector('[data-no]').onclick = () => dlg.close();
  dlg.querySelector('[data-yes]').onclick = () => { const f = pending; dlg.close(); pending = f;
    const i = document.createElement('input'); i.type = 'hidden'; i.name = 'confirmed'; i.value = '1'; f.append(i);
    f.requestSubmit(); };
  dlg.addEventListener('close', () => setTimeout(() => { pending = null; }, 0));

  document.addEventListener('click', e => { if (e.target.closest('[data-dismiss]')) e.target.closest('.flash').remove(); });
  // The − and + buttons of a quantity.
  document.addEventListener('click', e => {
    const b = e.target.closest('[data-step]');
    if (!b) return;
    const i = b.parentElement.querySelector('input');
    i.value = Math.min(+i.max, Math.max(+i.min, (+i.value || 1) + +b.dataset.step));
  });
  // Filters and the voucher list apply at once.
  document.addEventListener('change', e => { if (e.target.matches('[data-auto]')) e.target.form.requestSubmit(); });

  // Changing the voucher reloads the bill: keep the payment method that was already chosen.
  document.addEventListener('change', e => { if (e.target.name === 'method') document.querySelectorAll('[data-keep-method]').forEach(i => { i.value = e.target.value; }); });

  // Show only the fields that belong to the chosen option: <div data-when="Type=Restaurant">
  const sync = () => document.querySelectorAll('[data-when]').forEach(box => {
    const [name, value] = box.dataset.when.split('=');
    const form = box.closest('form');
    const el = [...form.querySelectorAll(`[name="${name}"]`)].find(i => i.type !== 'radio' || i.checked);
    const on = !!el && el.value === value;
    box.hidden = !on;
    box.querySelectorAll('input,select').forEach(i => { i.disabled = !on; });
  });
  document.addEventListener('change', sync);
  sync();
  // A page restored from the back button must be usable again.
  window.addEventListener('pageshow', e => { if (e.persisted) document.querySelectorAll('form button:disabled').forEach(b => { b.disabled = false; }); });
})();
