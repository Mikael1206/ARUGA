(function () {
  var wrap = document.querySelector('.ad-table-wrap[data-page-size]');
  if (!wrap) return;

  var pageSizeAttr = wrap.getAttribute('data-page-size');
  var pageSize = parseInt(pageSizeAttr, 10);
  if (!pageSize || pageSize < 1) return;

  var table = wrap.querySelector('table.ad-audit-paged');
  if (!table) return;

  var rows = Array.prototype.slice.call(table.querySelectorAll('tbody > tr'));
  var total = rows.length;
  if (total === 0) return;

  var pager = wrap.parentNode.querySelector('nav.ad-pager');
  if (!pager) return;

  var summary = pager.querySelector('.ad-pager-summary');
  var controls = pager.querySelector('.ad-pager-controls');
  var pageInfo = pager.querySelector('.ad-pager-info');
  var prevBtn = pager.querySelector('.ad-pager-prev');
  var nextBtn = pager.querySelector('.ad-pager-next');

  var totalPages = Math.ceil(total / pageSize);
  var currentPage = 1;

  function render() {
    var start = (currentPage - 1) * pageSize;
    var end = Math.min(start + pageSize, total);

    for (var i = 0; i < total; i++) {
      if (i >= start && i < end) {
        rows[i].removeAttribute('hidden');
      } else {
        rows[i].setAttribute('hidden', '');
      }
    }

    var visibleIndex = 0;
    for (var i = start; i < end; i++) {
      if (visibleIndex % 2 === 1) {
        rows[i].classList.add('ad-row-alt');
      } else {
        rows[i].classList.remove('ad-row-alt');
      }
      visibleIndex++;
    }

    if (summary) {
      summary.textContent = 'Showing ' + (start + 1) + '\u2013' + end + ' of ' + total + ' events';
    }

    if (pageInfo) {
      pageInfo.textContent = 'Page ' + currentPage + ' of ' + totalPages;
    }

    if (prevBtn) {
      prevBtn.disabled = (currentPage === 1);
    }
    if (nextBtn) {
      nextBtn.disabled = (currentPage === totalPages);
    }

    if (controls) {
      if (total <= pageSize) {
        controls.setAttribute('hidden', '');
      } else {
        controls.removeAttribute('hidden');
      }
    }
  }

  if (prevBtn) {
    prevBtn.addEventListener('click', function () {
      if (currentPage > 1) {
        currentPage--;
        render();
      }
    });
  }

  if (nextBtn) {
    nextBtn.addEventListener('click', function () {
      if (currentPage < totalPages) {
        currentPage++;
        render();
      }
    });
  }

  render();
})();
