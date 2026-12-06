// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

document.querySelectorAll("[data-follow-up-update]").forEach((form) => {
    const status = form.querySelector('[name="status"]');
    const outcome = form.querySelector('[name="outcome"]');
    const completionFields = form.querySelector("[data-completion-fields]");
    const nextFollowUpFields = form.querySelector("[data-next-follow-up-fields]");
    const nextDate = form.querySelector('[name="nextScheduledDate"]');
    const cancellationFields = form.querySelector("[data-cancellation-fields]");
    const cancellationReason = form.querySelector('[name="cancellationReason"]');

    const updateVisibility = () => {
        const isCompleted = status.value === "Completed";
        const isCancelled = status.value === "Cancelled";
        const needsAnotherFollowUp = outcome.value === "NeedsAnotherFollowUp";

        completionFields.hidden = !isCompleted;
        cancellationFields.hidden = !isCancelled;
        nextFollowUpFields.hidden = !isCompleted || !needsAnotherFollowUp;
        cancellationReason.required = isCancelled;
        nextDate.required = isCompleted && needsAnotherFollowUp;
    };

    status.addEventListener("change", updateVisibility);
    outcome.addEventListener("change", updateVisibility);
    updateVisibility();
});
