namespace Walter;

public sealed record AboutContent
{
    public string Heading {get;set;}="About Me";
    public string Subtitle {get;set;}="Getting to know the developer behind the code";
    public string BioHeading {get;set;}="Who I Am";
    public string Biography {get;set;}="I'm a system developer with a passion for building reliable, high-performance software. With a strong foundation in C# and the .NET ecosystem, I specialize in designing and implementing backend systems, APIs, and cloud-native applications.\n\nI believe in writing clean, maintainable code and following solid engineering principles. Whether it's architecting microservices or optimizing database queries, I focus on delivering solutions that are both elegant and efficient.";
    public string ListHeading {get;set;}="What I Do";
    public string Highlights {get;set;}="Backend Development with C# & .NET\nRESTful API Design & Implementation\nCloud Solutions with Azure\nDatabase Design & Optimization\nCI/CD Pipelines & DevOps\nSystem Architecture & Design Patterns";
    public bool UseSiteAccent {get;set;}
}
