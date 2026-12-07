using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage(
    "Performance",
    "CA1861:Avoid constant arrays as arguments",
    Scope = "namespaceanddescendants",
    Target = "~N:Viperball.DataServices.Data.Migrations",
    Justification = "EF Core generates migration index definitions; keep generated code reproducible.")]
