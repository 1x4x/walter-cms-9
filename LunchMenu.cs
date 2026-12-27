namespace Walter;

public sealed class LunchItem
{
    public string Name {get;set;}="";
    public decimal? Price {get;set;}
}

public sealed class LunchMenu
{
    public static DateOnly Today(){
        var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow,"Europe/Stockholm").DateTime);
        return today.DayOfWeek switch {
            DayOfWeek.Saturday=>today.AddDays(2), DayOfWeek.Sunday=>today.AddDays(1), _=>today
        };
    }
    public bool Weekdays {get;set;}
    public Dictionary<DateOnly,List<LunchItem>> Calendar {get;set;}=[];
    public string Hours {get;set;}="Mellan 11.00-14.00 Mån-Fre";
    public string Note {get;set;}="Dryck o salladsbuffé ingår!";
    public List<LunchItem> Items {get;set;}=[];
}
