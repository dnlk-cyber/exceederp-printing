function showApplicationVacancy(e) {
    var dropdown = e.container ? e.container.find("[name='VacancyId']").data("kendoDropDownList") : e.sender;
    if (!dropdown) return;

    var vacancy = dropdown.value() ? dropdown.dataItem() : null;
    var fields = dropdown.element.closest(".application-vacancy-fields");
    fields.find("#applicationJobTitle").val(vacancy && vacancy.JobTitle || "");
    fields.find(".application-vacancy-error").prop("hidden", !vacancy || !!vacancy.JobTitle);
}

function applicationWorkUnitParameters() {
    var vacancy = $(".application-vacancy-fields [name='VacancyId']").data("kendoDropDownList");
    return { VacancyId: vacancy ? vacancy.value() : null };
}

function selectOnlyApplicationWorkUnit(e) {
    var dropdown = e.sender;
    var fields = dropdown.element.closest(".application-vacancy-fields");
    var vacancy = fields.find("[name='VacancyId']").data("kendoDropDownList");
    var workUnits = dropdown.dataSource.view();
    if (!vacancy || workUnits.length !== 1 || String(workUnits[0].VacancyId) !== vacancy.value()) return;

    var workUnitId = String(workUnits[0].OrgStructureId);
    if (dropdown.value() !== workUnitId) {
        dropdown.value(workUnitId);
        dropdown.trigger("change");
    }
}
