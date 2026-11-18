// Delete jaise kaam se pehle pushti.
document.addEventListener('submit', function (e) {
    var msg = e.target.getAttribute('data-confirm');
    if (msg && !confirm(msg)) e.preventDefault();
});
// Filter dropdown badalte hi form submit.
document.querySelectorAll('form.auto-submit select').forEach(function (s) {
    s.addEventListener('change', function () { s.form.submit(); });
});

// Vittiya varsh (April se March) ke 12 mahine dropdown mein bharo. fyStart = "2026-04-01".
window.fillMonths = function (sel, fyStart, selected) {
    var names = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
    var keep = selected || sel.value;
    sel.innerHTML = '';
    sel.add(new Option('-- माह --', ''));
    if (!fyStart) return;
    var y = parseInt(fyStart.substring(0, 4), 10), m = parseInt(fyStart.substring(5, 7), 10) - 1;
    for (var i = 0; i < 12; i++) {
        var mm = (m + i) % 12, yy = y + Math.floor((m + i) / 12);
        var v = yy + '-' + String(mm + 1).padStart(2, '0') + '-01';
        sel.add(new Option(names[mm] + ' ' + yy, v, false, v === keep));
    }
};
