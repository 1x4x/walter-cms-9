namespace Walter;

public sealed class LunchItem
{
    public string Name {get;set;}="";
    public decimal? Price {get;set;}
}

public sealed class LunchMenu
{
    public static DateOnly Today()=>DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow,"Europe/Stockholm").DateTime);
    public static DateOnly Monday(DateOnly day)=>day.AddDays(-(((int)day.DayOfWeek+6)%7));
    public static DateOnly CurrentWorkday(){
        var today=Today();
        return today.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? Monday(today) : today;
    }
    public bool Weekdays {get;set;}
    public Dictionary<DateOnly,List<LunchItem>> Calendar {get;set;}=[];
    public string Hours {get;set;}="Mellan 11.00-14.00 Mån-Fre";
    public string Note {get;set;}="Dryck o salladsbuffé ingår!";
    public List<LunchItem> Items {get;set;}=[];
}
