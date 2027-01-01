// The phone menu is a native popover. Blazor changes pages without a reload, so it has to be closed after navigation.
Blazor.addEventListener('enhancedload', () => {
  const menu = document.getElementById('phone-menu');
  if (menu?.matches(':popover-open')) {
    menu.hidePopover();
  }
});

// A double click must not send a form twice.
document.addEventListener('submit', event => {
  const form = event.target;
  if (form.method !== 'post') {
    return;
  }

  if (form.dataset.sent) {
    event.preventDefault();
  }

  form.dataset.sent = 'true';
});

// The Back button can show the old page again, and then its forms must work.
window.addEventListener('pageshow', () =>
  document.querySelectorAll('form[data-sent]').forEach(form => delete form.dataset.sent));
