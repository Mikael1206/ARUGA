(function () {
  "use strict";

  var shell = document.querySelector(".app-shell");
  var toggle = document.querySelector(".app-sidebar-toggle");

  if (!shell || !toggle) {
    return;
  }

  toggle.addEventListener("click", function () {
    var expanded = shell.classList.toggle("app-shell--expanded");
    toggle.setAttribute("aria-expanded", expanded ? "true" : "false");
    toggle.setAttribute("aria-label", expanded ? "Collapse sidebar" : "Expand sidebar");
  });
})();
