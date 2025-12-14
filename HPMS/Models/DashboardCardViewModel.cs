namespace HPMS
{
    public class DashboardCardViewModel
    {
        public string Title { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string? Subtitle { get; set; }
        public string Icon { get; set; } = string.Empty;
        public string CardClass { get; set; } = string.Empty;
        public string TextClass { get; set; } = string.Empty;
        public string ButtonClass { get; set; } = "btn-outline-primary";
        public string? ActionUrl { get; set; }
        public string ActionText { get; set; } = "View Details";
    }
}