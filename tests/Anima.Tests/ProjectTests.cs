namespace Anima.Tests;

public sealed class ProjectTests : IDisposable
{
    private readonly string home = Directory.CreateTempSubdirectory().FullName;
    private readonly ProjectData project;
    private string FileName => Path.Combine(home, "Roads.anima.json");
    private const string Normal = "road_n.dds";

    public ProjectTests()
    {
        string Pack(string name, bool normal = true)
        {
            var root = Directory.CreateDirectory(Path.Combine(home, name)).FullName;
            foreach (var path in new[] { "road.dds", "tree.dds", "tree_n.dds", "ice.dds", "snow.dds" })
                File.WriteAllText(Path.Combine(root, path), path);
            if (normal) File.WriteAllText(Path.Combine(root, Normal), Normal);
            return root;
        }
        string root = Pack("Current");
        Candidate[] inputs = [new(Pack("A", false)), new(Pack("B")), new(Pack("Copy")),
            new(Path.Combine(Pack("Single"), Normal), @"textures\custom_n.dds")];
        var sources = TextureSource.Index(inputs);
        ProjectData.Identify(sources);
        var rows = TextureSet.Group(sources);
        var review = new Review();
        foreach (var row in rows.Where(r => r.Key is "road" or "tree"))
            review.Pick(row.Key, row.Read(root, 1), row.Read(root, 0), 1);
        var road = rows.Single(r => r.Key == "road");
        review.Override("road", Normal, new Decision("Exception", sources[1].Provider,
            road.Read(root, 2).Maps[Normal], BaselineHash: road.Read(root, 0).Hash(Normal)));
        review.ToggleExclusion("road", sources[2].Provider);
        review.ToggleLock("road");
        review.Apply(["ice"], sources[2].Provider, "Category · Landscape");
        review.Defer("snow", 1);
        project = ProjectData.Capture("Roads", root, false, sources, inputs, review.Snapshot,
            ProjectView.Start with { Pin = sources[1].Provider.Reference, Focus = "road", Scroll = 22 }, 1, rows);
    }

    public void Dispose() => Directory.Delete(home, true);

    private static bool Verified(OpenedProject opened, string key = "road")
    {
        var row = opened.Rows.Single(r => r.Key == key);
        var pick = opened.Review.Get(key)!;
        Assert.False(row.Resolved(pick));
        foreach (var result in row.Revalidate(opened.Data.Root, pick)) row.Accept(result);
        return row.Resolved(pick);
    }

    [Fact]
    public void ReorderRetainsExactPicksAndNoHistory()
    {
        var reordered = project with { Sources = project.Sources.Reverse().ToArray() };
        string digest = ProjectFile.Save(FileName, reordered, null);
        var saved = ProjectFile.Read(FileName);
        Assert.Equal(digest, saved.Digest);
        var open = saved.Data.Open();
        Assert.Equal(project.View, open.Data.View);
        Assert.Equal(@"textures\custom_n.dds", open.Inputs[0].Relative);
        Assert.True(Verified(open));
        var d = open.Review.Get("road")!;
        Assert.True(d.Locked);
        Assert.Equal("Missing normal", d.Group!.Warning);
        Assert.Equal(4, d.Source!.Id);
        Assert.Equal(3, d.Exceptions[Normal].Source!.Id);
        Assert.True(open.Review.Excluded("road", open.Sources[1].Provider));
        Assert.Equal("Category · Landscape", open.Review.Get("ice")!.Scope);
        Assert.True(open.Review.Get("ice")!.Pending);
        Assert.Equal("Deferred", open.Review.Get("snow")!.Action);
        Assert.Null(open.Review.Move(false));
    }

    [Theory]
    [InlineData("B", Normal)]
    [InlineData("Current", Normal)]
    [InlineData("A", "road.dds")]
    public void ChangesInvalidateOnlyAffectedSets(string folder, string map)
    {
        File.WriteAllText(Path.Combine(home, folder, map), "changed");
        var open = project.Open();
        Assert.False(Verified(open));
        Assert.True(Verified(open, "tree"));
        Assert.True(open.Review.Get("road")!.Locked);
    }

    [Fact]
    public void MissingOverrideNeverFallsBackToDuplicate()
    {
        string moved = Path.Combine(home, "Moved");
        Directory.Move(Path.Combine(home, "B"), moved);
        var open = project.Open();
        Assert.False(Verified(open));
        Assert.True(Verified(open, "tree"));
        open.Inputs[1] = new(moved);
        var fresh = TextureSource.Refresh(open.Inputs, open.Sources);
        Assert.True(Verified(open with { Rows = ProjectData.Group(fresh, open.Review.Snapshot) }));
        File.WriteAllText(Path.Combine(moved, Normal), "different");
        Assert.False(Verified(open with { Rows = ProjectData.Group(fresh, open.Review.Snapshot) }));
    }

    [Fact]
    public void ChangedMembershipPreservesPriorLock()
    {
        File.WriteAllText(Path.Combine(home, "Single", "unused.dds"), "other");
        File.WriteAllText(Path.Combine(home, "A", Normal), "new member");
        var open = project.Open();
        Assert.False(Verified(open));
        Assert.True(open.Review.Get("road")!.Locked);
        Assert.Equal(0, open.Rows.Single(r => r.Key == "tree").Added);
    }

    [Fact]
    public void NewCompetitorSurvivesAnotherSaveWithoutSubstituting()
    {
        // A previously indexed, empty provider has acquired one competing set.
        var folder = Directory.CreateDirectory(Path.Combine(home, "New")).FullName;
        var extra = new ProjectInput(Guid.NewGuid(), folder, "folder", null, null, []);
        File.Copy(Path.Combine(home, "A", "road.dds"), Path.Combine(folder, "road.dds"));
        var open = (project with { Sources = [.. project.Sources, extra] }).Open();
        var data = ProjectData.Capture(project.Name, project.Root, false, open.Sources, open.Inputs,
            open.Review.Snapshot, project.View, 2, open.Rows);
        ProjectFile.Save(FileName, data, null);
        var after = ProjectFile.Read(FileName).Data.Open();
        var row = Assert.Single(after.Rows, r => r.Added > 0);
        Assert.Equal("road", row.Key);
        var pick = after.Review.Get(row.Key)!;
        Assert.True(row.Added > pick.Generation);
        Assert.True(pick.Locked);
        Assert.Equal(project.Sources[0].Key, pick.Source!.Reference);
        Assert.True(Verified(after));
    }

    [Fact]
    public void RejectDuplicateSourcesInvalidMembersAndTraversal()
    {
        Assert.Throws<InvalidDataException>(() => (project with { Sources = [.. project.Sources, project.Sources[0]] }).Validate());
        Assert.Throws<ArgumentException>(() => (project with { View = project.View with { Focus = @"..\escape" } }).Validate());
        var proof = project.Choices["road"].Maps!;
        proof["road.dds"] = proof["road.dds"] with { Member = "road.dds" };
        Assert.Throws<InvalidDataException>(project.Validate);
    }

    [Fact]
    public void OrphanSurvivesCompleteRemoval()
    {
        foreach (var source in project.Sources.Take(3))
            foreach (string path in source.Paths.Where(p => p.StartsWith("tree", StringComparison.Ordinal)))
                File.Delete(Path.Combine(source.Origin, path));
        var opened = project.Open();
        Assert.False(Verified(opened, "tree"));
        Assert.Empty(opened.Rows.Single(r => r.Key == "tree").Sources);
    }

    [Fact]
    public void BackupSurvivesFailedSaveStaleWriterAndInterruptedWrite()
    {
        var digest = ProjectFile.Save(FileName, project, null);
        File.WriteAllText(FileName + ".tmp", "{");
        var second = project with { Name = "Second" };
        string current = ProjectFile.Save(FileName, second, digest);
        Assert.Throws<IOException>(() => ProjectFile.Save(FileName, project, digest));
        File.SetAttributes(FileName, FileAttributes.ReadOnly);
        try { Assert.Throws<UnauthorizedAccessException>(() => ProjectFile.Save(FileName, project, current)); }
        finally { File.SetAttributes(FileName, FileAttributes.Normal); }
        Assert.Equal(current, ProjectFile.Read(FileName).Digest);
        File.WriteAllText(FileName, "{");
        Assert.Throws<InvalidDataException>(() => ProjectFile.Save(FileName, project, current));
        Assert.Equal(digest, ProjectFile.Read(FileName, true).Digest);
        Assert.Equal("{", File.ReadAllText(FileName));
    }

    [Theory]
    [InlineData("Data")]
    [InlineData("Overwrite")]
    [InlineData("output")]
    [InlineData("A")]
    [InlineData("Current")]
    public void RefuseAssetAndDeploymentTrees(string directory)
    {
        string path = Path.Combine(Directory.CreateDirectory(Path.Combine(home, directory)).FullName, "x.anima.json");
        Assert.Throws<ArgumentException>(() => ProjectFile.Save(path, project, null));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void ValidateBeforeReplacing()
    {
        var digest = ProjectFile.Save(FileName, project, null);
        Assert.Throws<ArgumentException>(() => ProjectFile.Save(Path.Combine(home, "absent", "x.anima.json"), project, null));
        Assert.Throws<InvalidDataException>(() => ProjectFile.Save(FileName, project with { Sources = [] }, digest));
        Assert.Throws<InvalidDataException>(() => ProjectFile.Save(FileName, project with { Version = 2 }, digest));
        Assert.Equal(digest, ProjectFile.Read(FileName).Digest);
        File.WriteAllText(FileName, "{\"version\":2}");
        Assert.Throws<InvalidDataException>(() => ProjectFile.Read(FileName));
    }
}
