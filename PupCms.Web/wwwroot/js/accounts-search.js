// Client-side account search filter.
// Filters the rendered table rows by Full name, Email, and Student ID
// (case-insensitive). Runs on the Search button, on Enter in the input,
// and when the box is cleared. No network calls.
// Coordinates with table-pager.js via data-search-hidden attribute.

(function () {
    "use strict";

    var input = document.getElementById("ad-account-search");
    var btn = document.getElementById("ad-search-btn");
    var tbody = document.getElementById("ad-accounts-body");
    if (!tbody) return;
    var rows = tbody.querySelectorAll("tr[data-ad-name]");
    var noResults = document.getElementById("ad-no-results");
    var wrap = tbody.closest("[data-page-size]");

    if (!input || !btn || rows.length === 0) return;

    function filter() {
        var term = input.value.trim().toLowerCase();
        var visible = 0;

        for (var i = 0; i < rows.length; i++) {
            var row = rows[i];
            var name = (row.getAttribute("data-ad-name") || "").toLowerCase();
            var email = (row.getAttribute("data-ad-email") || "").toLowerCase();
            var studentId = (row.getAttribute("data-ad-student-id") || "").toLowerCase();

            if (term === "" || name.indexOf(term) !== -1 || email.indexOf(term) !== -1 || studentId.indexOf(term) !== -1) {
                row.removeAttribute("data-search-hidden");
                visible++;
            } else {
                row.setAttribute("data-search-hidden", "true");
            }
        }

        if (noResults) {
            noResults.hidden = visible > 0;
        }

        // Tell pager to re-render
        if (wrap && wrap._pagerReset) {
            wrap._pagerReset();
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
