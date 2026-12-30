(() => {
  const toast = document.querySelector(".toast-message");
  let toastTimer;

  const showToast = (message) => {
    if (!toast) return;
    toast.textContent = message;
    toast.classList.add("visible");
    window.clearTimeout(toastTimer);
    toastTimer = window.setTimeout(() => toast.classList.remove("visible"), 2800);
  };

  document.querySelectorAll("[data-toast]").forEach((button) => {
    button.addEventListener("click", () => showToast(button.dataset.toast));
  });

  const search = document.querySelector("#member-search");
  if (search) {
    const rows = [...document.querySelectorAll(".member-row")];
    const empty = document.querySelector(".empty-search");
    search.addEventListener("input", () => {
      const query = search.value.trim().toLocaleLowerCase("fr");
      let visibleCount = 0;
      rows.forEach((row) => {
        const matches = row.dataset.member.includes(query);
        row.hidden = !matches;
        if (matches) visibleCount += 1;
      });
      if (empty) empty.hidden = visibleCount > 0;
    });
  }

  document.querySelectorAll("[data-table-search]").forEach((input) => {
    const table = input.closest(".panel")?.querySelector("tbody");
    if (!table) return;
    const rows = [...table.querySelectorAll("tr[data-search]")];
    const empty = input.closest(".panel")?.querySelector(".empty-search");
    input.addEventListener("input", () => {
      const query = input.value.trim().toLocaleLowerCase("fr");
      let visible = 0;
      rows.forEach((row) => {
        const matches = row.dataset.search.includes(query);
        row.hidden = !matches;
        if (matches) visible += 1;
      });
      if (empty) empty.hidden = visible > 0;
    });
  });

  const attendanceList = document.querySelector("#attendance-list");
  if (attendanceList) {
    const updateAttendanceCount = () => {
      const checks = [...attendanceList.querySelectorAll('input[type="checkbox"]')];
      const count = checks.filter((checkbox) => checkbox.checked).length;
      const output = document.querySelector("#present-count");
      if (output) output.textContent = String(count);
    };
    attendanceList.addEventListener("change", updateAttendanceCount);
    updateAttendanceCount();
  }

  const markAll = document.querySelector("[data-mark-all]");
  if (markAll) {
    markAll.addEventListener("click", () => {
      document.querySelectorAll(".notification-row").forEach((row) => {
        row.classList.remove("unread");
        row.classList.add("read");
        row.querySelector(".unread-dot")?.remove();
      });
      document.querySelector("[data-notification-count]")?.remove();
      showToast("Toutes les notifications sont marquées comme lues.");
    });
  }

  const demoForm = document.querySelector("[data-demo-form]");
  demoForm?.addEventListener("submit", (event) => {
    event.preventDefault();
    showToast("Modifications prêtes — la sauvegarde sera reliée au compte coach.");
  });
})();
