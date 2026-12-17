// Підтвердження небезпечних дій: <form data-confirm="Текст питання">
document.addEventListener('submit', function (e) {
    const form = e.target;
    const text = form.getAttribute && form.getAttribute('data-confirm');
    if (text && !window.confirm(text)) e.preventDefault();
});
