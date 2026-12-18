// Client-side admin user search filter.
// Filters the rendered table rows by Full name and Email
// (case-insensitive). Runs on the Search button, on Enter in the input,
// and when the box is cleared. No network calls.

(function () {
    "use strict";

    var input = document.getElementById("ad-admin-search");
    var btn = document.getElementById("ad-admin-search-btn");
    var rows = document.querySelectorAll("#ad-admin-users-body tr[data-ad-name]");
    var noResults = document.getElementById("ad-admin-no-results");

    if (!input || !btn || rows.length === 0) return;

    function filter() {
        var term = input.value.trim().toLowerCase();
        var visible = 0;

        for (var i = 0; i < rows.length; i++) {
            var row = rows[i];
            var name = (row.getAttribute("data-ad-name") || "").toLowerCase();
            var email = (row.getAttribute("data-ad-email") || "").toLowerCase();

            if (term === "" || name.indexOf(term) !== -1 || email.indexOf(term) !== -1) {
                row.hidden = false;
                visible++;
            } else {
                row.hidden = true;
            }
        }

        if (noResults) {
            noResults.hidden = visible > 0;
        }
    }

    btn.addEventListener("click", filter);

    input.addEventListener("keydown", function (e) {
        if (e.key === "Enter") {
            e.preventDefault();
            filter();
        }
    });

    input.addEventListener("input", function () {
        if (input.value.trim() === "") {
            filter();
        }
    });
})();
