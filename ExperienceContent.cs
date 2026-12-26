namespace Walter;

public sealed record RoleEntry
{
    public string JobTitle {get;set;}="";
    public string Company {get;set;}="";
    public string DateRange {get;set;}="";
    public string Description {get;set;}="";
    internal bool Complete => new[]{JobTitle,Company,DateRange,Description}.All(s=>!string.IsNullOrWhiteSpace(s));
}

public sealed record ExperienceContent
{
    public string Heading {get;set;}="Experience";
    public string Subtitle {get;set;}="My professional journey";
    public bool UseSiteAccent {get;set;}
    public List<RoleEntry> Roles {get;set;}=[];
    public ExperienceContent Copy()=>this with { Roles=Roles.Select(r=>r with {}).ToList() };
    public static ExperienceContent Example()=>new(){
        Roles=[
                new() { JobTitle = "Senior System Developer", Company = "Tech Solutions AB", DateRange = "2023 - Present", Description = "Leading development of cloud-native microservices. Architecting scalable backend systems with .NET 8 and Azure. Mentoring junior developers and driving best practices across the team." },
                new() { JobTitle = "System Developer", Company = "Digital Innovations Inc", DateRange = "2021 - 2023", Description = "Developed and maintained enterprise-grade APIs and backend services. Implemented CI/CD pipelines and automated testing. Migrated legacy systems to modern .NET architecture." },
                new() { JobTitle = "Junior Developer", Company = "StartUp Labs", DateRange = "2019 - 2021", Description = "Built full-stack web applications using ASP.NET Core and SQL Server. Collaborated in agile teams to deliver features for SaaS products. Gained experience in database design and REST API development." }
        ]
    };
}
