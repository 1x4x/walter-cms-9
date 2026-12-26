namespace Walter;

public sealed class HeroContent
{
    public string Greeting { get; set; } = "Hello, I'm";
    public string Name { get; set; } = "Walter";
    public string Title { get; set; } = "System Developer";
    public string Description { get; set; } = "I build robust, scalable systems and backend solutions using C#, .NET, and modern cloud technologies. Passionate about clean architecture, performance optimization, and delivering reliable software.";
    public string Portrait { get; set; } = "/walter.jpg";
    public string[] Values { get; set; } = ["20+", "400+", "50+"];
    public string[] Labels { get; set; } = ["Years Experience", "Projects Completed", "Technologies"];
    public string Work { get; set; } = "";
    public string Contact { get; set; } = "";
    public bool UseSiteAccent { get; set; }

    public HeroContent Copy() {
        var copy=(HeroContent)MemberwiseClone();
        copy.Values=[..Values];
        copy.Labels=[..Labels];
        return copy;
    }
}
