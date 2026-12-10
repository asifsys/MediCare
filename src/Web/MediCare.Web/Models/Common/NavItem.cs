namespace MediCare.Web.Models.Common;

/// <summary>
/// One entry of the navigation menu. The Roles list decides which kinds of users see the entry, so a patient
/// is not shown admin pages. This only hides links; the services still enforce permissions.
/// </summary>
public sealed record NavItem(
    string Icon,
    string Label,
    string Href,
    string Roles,   // comma-separated: "Patient,Doctor,Admin"
    bool SectionHeader = false);