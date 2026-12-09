namespace StsServiceDesk.Infrastructure.Seeding;

/// <summary>Stable ids so a re-seed of an empty database is predictable in the walkthrough.</summary>
public static class DemoIds
{
    public static readonly Guid AlexRivera = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid JordanHale = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid MorganEllis = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public static readonly Guid Rivergate = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    public static readonly Guid Lakeside = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");
    public static readonly Guid PrairieLantern = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003");
    public static readonly Guid CedarAndMain = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000004");

    public static readonly Guid RivergateProjector = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001");
    public static readonly Guid RivergateSound = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    public static readonly Guid RivergateScreen = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000003");
    public static readonly Guid LakesideProjector = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000004");
    public static readonly Guid LakesideSound = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000005");
    public static readonly Guid PrairieScreen = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000006");
    public static readonly Guid CedarProjector = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000007");
}
