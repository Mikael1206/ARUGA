// Generic client-side table pager.
// Attaches to any table wrapper that carries a data-page-size attribute.
// Paginates <tbody> rows and renders a <nav class="ad-pager"> with
// Previous/Next buttons, item summary, and page indicator.
// Respects existing [hidden] attributes set by search/filter scripts
// and recalculates pagination when rows are shown/hidden externally.

(function () {
  "use strict";

  function initPager(wrap) {
    var pageSizeAttr = wrap.getAttribute("data-page-size");
    var pageSize = parseInt(pageSizeAttr, 10);
    if (!pageSize || pageSize < 1) return;

    var table = wrap.querySelector("table");
    if (!table) return;

    var rows = Array.prototype.slice.call(table.querySelectorAll("tbody > tr"));
    var total = rows.length;
    if (total === 0) return;

    var pager = wrap.querySelector("nav.ad-pager");
    if (!pager) return;

    var summary = pager.querySelector(".ad-pager-summary");
    var controls = pager.querySelector(".ad-pager-controls");
    var pageInfo = pager.querySelector(".ad-pager-info");
    var prevBtn = pager.querySelector(".ad-pager-prev");
    var nextBtn = pager.querySelector(".ad-pager-next");

    var currentPage = 1;

    function getVisibleRows() {
      return rows.filter(function (row) {
        return !row.hasAttribute("hidden");
      });
    }

    function render() {
      var visible = getVisibleRows();
      var vTotal = visible.length;
      if (vTotal === 0) {
        if (pageInfo) pageInfo.textContent = "Page 0 of 0";
        if (summary) summary.textContent = "No results";
        if (prevBtn) prevBtn.disabled = true;
        if (nextBtn) nextBtn.disabled = true;
        return;
      }

      var totalPages = Math.ceil(vTotal / pageSize);
      if (currentPage > totalPages) currentPage = totalPages;

      var visibleStart = (currentPage - 1) * pageSize;
      var visibleEnd = Math.min(visibleStart + pageSize, vTotal);

      // Hide all rows first, then show the current page slice
      var shownSet = new Set();
      for (var i = visibleStart; i < visibleEnd; i++) {
        shownSet.add(visible[i]);
      }

      for (var j = 0; j < rows.length; j++) {
        var row = rows[j];
        // If the row is search-hidden, keep it hidden
        if (row.getAttribute("data-search-hidden") === "true") {
          row.setAttribute("hidden", "");
        } else if (shownSet.has(row)) {
          row.removeAttribute("hidden");
        } else {
          row.setAttribute("hidden", "");
        }
      }

      // Alternating row classes
      var vIdx = 0;
      for (var k = visibleStart; k < visibleEnd; k++) {
        if (vIdx % 2 === 1) {
          visible[k].classList.add("ad-row-alt");
        } else {
          visible[k].classList.remove("ad-row-alt");
        }
        vIdx++;
      }

      var globalStartIndex = visibleStart;
      var globalEndIndex = visibleEnd;
      if (summary) {
        summary.textContent = "Showing " + (globalStartIndex + 1) + "\u2013" + globalEndIndex + " of " + vTotal;
      }

      if (pageInfo) {
        pageInfo.textContent = "Page " + currentPage + " of " + totalPages;
      }

      if (prevBtn) prevBtn.disabled = (currentPage === 1);
      if (nextBtn) nextBtn.disabled = (currentPage === totalPages);

      if (controls) {
        if (vTotal <= pageSize) {
          controls.setAttribute("hidden", "");
        } else {
          controls.removeAttribute("hidden");
        }
      }
    }

    if (prevBtn) {
      prevBtn.addEventListener("click", function () {
        if (currentPage > 1) {
          currentPage--;
          render();
        }
      });
    }

    if (nextBtn) {
      nextBtn.addEventListener("click", function () {
        var visible = getVisibleRows();
        var totalPages = Math.ceil(visible.length / pageSize);
        if (currentPage < totalPages) {
          currentPage++;
          render();
        }
      });
    }

    // Expose a reset function for search scripts to call
    wrap._pagerReset = function () {
      currentPage = 1;
      render();
    };

    render();
  }

  // Attach to all table wrappers with data-page-size
  var wrappers = document.querySelectorAll("[data-page-size]");
  for (var i = 0; i < wrappers.length; i++) {
    initPager(wrappers[i]);
  }
})();
