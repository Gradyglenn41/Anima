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
    public void CompareGameLocationsByDirectoryAndMode()
    {
        var game = project with { Game = true, Root = Path.Combine(home, "Game", "Data") };
        Assert.False(game.DifferentGame(game.Root.ToUpperInvariant() + Path.DirectorySeparatorChar));
        Assert.True(game.DifferentGame(Path.Combine(home, "Other", "Data")));
        Assert.False(project.DifferentGame(game.Root));
        Assert.False(game.DifferentGame(null));
    }

    [Fact]
    public void ProtectBothGameTreesBeforeCreatingAnyProjectFiles()
    {
        string saved = Directory.CreateDirectory(Path.Combine(home, "Game", "Data")).FullName;
        string launch = Directory.CreateDirectory(Path.Combine(home, "Other", "Data")).FullName;
        var game = project with { Root = saved, Game = true };
        foreach (string name in new[] { "Game", "Other" })
        {
            string root = Path.Combine(home, name);
            foreach (string folder in new[] { root, Directory.CreateDirectory(Path.Combine(root, "Tools")).FullName })
                Assert.Throws<ArgumentException>(() => ProjectFile.Save(Path.Combine(folder, "x.anima.json"), game, null, launch));
            Assert.Empty(Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories));
        }
        string sibling = Directory.CreateDirectory(Path.Combine(home, "GameProjects")).FullName;
        Assert.NotEmpty(ProjectFile.Save(Path.Combine(sibling, "x.anima.json"), game, null, launch));
        Assert.Throws<ArgumentException>(() => ProjectFile.Save(Path.Combine(home, "Other", "x.anima.json"), project, null, launch));
    }

    [Theory]
    [InlineData("road")]
    [InlineData("tree")]
    public void LockOnlyEditRetainsInFlightEvidence(string key)
    {
        var open = project.Open();
        var row = open.Rows.Single(r => r.Key == key);
        row.Checking = true;
        var pick = open.Review.Get(key)!;
        var reads = row.Revalidate(project.Root, pick);
        open.Review.ToggleLock(key);
        var current = open.Review.Get(key)!;
        Assert.NotEqual(pick.Locked, current.Locked);
        Assert.True(row.FinishVerification(pick, current, reads));
        Assert.True(row.Resolved(current));
    }

    [Fact]
    public void ChangedPickDiscardsOldReadsAndCanBeRetried()
    {
        var open = project.Open();
        var row = open.Rows.Single(r => r.Key == "tree");
        row.Checking = true;
        var pick = open.Review.Get(row.Key)!;
        var reads = row.Revalidate(project.Root, pick);
        open.Review.Pick(row.Key, row.Read(project.Root, 2), row.Read(project.Root, 0), 2);
        var current = open.Review.Get(row.Key)!;
        Assert.False(row.FinishVerification(pick, current, reads));
        Assert.False(row.FinishVerification(pick, null, reads));
        Assert.Empty(row.Results);
        Assert.True(row.Checking);
        Assert.True(row.FinishVerification(current, current, row.Revalidate(project.Root, current)));
        Assert.True(row.Resolved(current));
    }

    [Fact]
    public void ChangedQueueReopensOnTheSavedNormalAfterBackgroundReads()
    {
        var view = project.View with { Queue = "Changed sources", Focus = "tree", Inspect = true,
            Map = "tree_n.dds", Maps = true, Scroll = 0 };
        ProjectFile.Save(FileName, project with { View = view }, null);
        File.WriteAllText(Path.Combine(home, "A", "tree_n.dds"), "new normal");
        File.WriteAllText(Path.Combine(home, "B", Normal), "also changed");

        // Real WPF controls on a dedicated STA. No native picker or user input.
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var app = new Viewer.App();
                app.Dispatcher.InvokeAsync(async () =>
                {
                    try
                    {
                        app.InitializeComponent();
                        var window = new Viewer.MainWindow
                        {
                            ShowActivated = false, ShowInTaskbar = false,
                            WindowStartupLocation = System.Windows.WindowStartupLocation.Manual,
                            Left = -30000, Top = -30000
                        };
                        window.Show();
                        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ContextIdle);
                        await window.OpenProject(FileName, false);
                        for (int i = 0; i < 200 && !window.Verification.Text.StartsWith("Checked"); i++)
                            await Task.Delay(25);
                        Assert.StartsWith("Checked 2", window.Verification.Text);
                        Assert.Equal(2, window.Files.Items.Count);
                        Assert.Equal(view.Focus, Assert.IsType<TextureSet>(window.Files.SelectedItem).Key);
                        Assert.True(window.Inspect.IsVisible);
                        Assert.Equal(view.Map, window.PathLabel.Text);
                        Assert.Equal(view.Map, window.CurrentView().Map);
                        window.Height = 680;
                        window.UpdateLayout();
                        Assert.False(window.ProjectBar.IsVisible);
                        Assert.True(window.Notice.IsVisible);
                        Assert.Contains("2 changed or unavailable", window.Notice.Text);
                        window.Height = 930;
                        // A small Windows desktop can constrain the requested height.
                        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ContextIdle);
                        Assert.Equal(window.ActualHeight < 800, window.Notice.IsVisible);
                        Assert.NotEqual(window.Notice.IsVisible, window.Verification.IsVisible);
                        Assert.False(File.Exists(FileName + ".bak"));
                    }
                    catch (Exception ex) { failure = ex; }
                    finally { app.Shutdown(); }
                }, System.Windows.Threading.DispatcherPriority.Background);
                app.Run();
            }
            catch (Exception ex) { failure = ex; }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "WPF verification timed out");
        Assert.Null(failure);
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

    [Fact]
    public void PendingScopesAreSpecificAndApprovalIsOneUndoablePage()
    {
        var opened = project.Open();
        var a = opened.Sources[0].Provider;
        var b = opened.Sources[1].Provider;
        var review = new Review();
        review.Apply(["tree"], a, "Category · Woods");
        review.Apply(["tree"], b, "Folder only · Trees");
        review.Apply(["tree", "road", "ice"], a, "Whole provider");
        Assert.Equal(b, review.Get("tree")!.Source);
        Proposal Read(string key) => Proposal.Read(opened.Rows.Single(r => r.Key == key), review.Get(key)!,
            project.Root, false, false);
        Assert.False(review.Approve([Read("road")], 2));
        var page = new[] { Read("tree") };
        Assert.True(review.Approve(page, 2));
        Assert.True(review.Get("ice")!.Pending);
        Assert.False(review.Get("tree")!.Pending);
        var data = ProjectData.Capture("Saved", project.Root, false, opened.Sources, opened.Inputs,
            review.Snapshot, project.View, 2, opened.Rows);
        ProjectFile.Save(FileName, data, null);
        Assert.True(Verified(ProjectFile.Read(FileName).Data.Open(), "tree"));
        Assert.Equal("tree", review.Move(false));
        Assert.True(review.Get("tree")!.Pending);
        review.ToggleLock("tree");
        Assert.False(review.Approve(page, 2));
        review.ToggleLock("tree");
        review.Defer("tree", 2);
        Assert.False(review.Approve(page, 2));
    }


    [Fact]
    public void PlanUsesApprovedExceptionAndSkipsBaselineDuplicates()
    {
        var before = ExportPlan.Create(project, null);
        Assert.Empty(before.Files);
        Assert.Equal(2, before.Pending);
        File.WriteAllText(Path.Combine(home, "B", Normal), "replacement");
        var changed = ExportPlan.Create(project, null);
        Assert.Equal(1, changed.Blocked);
        Assert.All(changed.Lines.Where(l => l.Set == "tree"), l => Assert.Null(l.Blocker));

        var open = project.Open();
        var road = open.Rows.Single(r => r.Key == "road");
        open.Review.ToggleLock("road");
        open.Review.Override("road", Normal, new Decision("Exception", open.Sources[1].Provider,
            road.Read(project.Root, 2).Maps[Normal], BaselineHash: road.Read(project.Root, 0).Hash(Normal)));
        var revised = ProjectData.Capture(project.Name, project.Root, false, open.Sources, open.Inputs,
            open.Review.Snapshot, project.View, 2, open.Rows);
        var line = Assert.Single(ExportPlan.Create(revised, null).Files);
        Assert.Equal(Normal, line.Path);
        Assert.Equal(project.Sources[1].Key, line.Source);
        Assert.Contains("exception", line.Dependency);
    }

    [Fact]
    public void WholeSetBlocksOnMissingNormalAndGameMiss()
    {
        var choices = project.Choices;
        choices["road"].Exceptions.Clear();
        Assert.Equal(1, ExportPlan.Create(project, null).Blocked);
        var open = project.Open();
        var tree = open.Rows.Single(r => r.Key == "tree");
        var current = tree.Read(project.Root, 0);
        Assert.Null(Proposal.BaselineWarning(current, ["tree.dds"], true, false));
        Assert.NotNull(Proposal.BaselineWarning(current, ["tree.dds"], true, true));
        Assert.NotNull(Proposal.BaselineWarning(current, ["tree_m.dds"], true, false));
        Assert.NotNull(Proposal.BaselineWarning(current, ["tree_msn.dds"], false, false));
    }


    [Theory]
    [InlineData("tree.dds")]
    [InlineData("tree_n.dds")]
    [InlineData("tree_g.dds")]
    public void EmptyMapBlocksBatchAndSavedSetUntilExplicitRepair(string path)
    {
        File.WriteAllText(Path.Combine(home, "A", path), "");
        File.WriteAllText(Path.Combine(home, "B", path), "replacement");
        var open = project.Open();
        var tree = open.Rows.Single(r => r.Key == "tree");
        var preview = Viewer.Preview.Load(path, project.Root, open.Sources[0]);
        Assert.Null(preview.Image);
        Assert.Equal("Empty DDS", preview.Detail);
        Assert.NotNull(preview.Sample.Sha256);

        var batch = new Review();
        batch.Apply(["tree"], open.Sources[0].Provider);
        var proposal = Proposal.Read(tree, batch.Get("tree")!, project.Root, false, false);
        Assert.Equal("Empty DDS", proposal.Blocker);
        Assert.False(batch.Approve([proposal], 2));
        Assert.True(batch.Get("tree")!.Pending);

        // A v1 project can already contain the true hash of a zero-byte input.
        open.Review.Pick("tree", tree.Read(project.Root, 1), tree.Read(project.Root, 0), 2);
        var projectId = Guid.NewGuid();
        ProjectData Capture() => ProjectData.Capture(project.Name, project.Root, false, open.Sources,
            open.Inputs, open.Review.Snapshot, project.View, 2, open.Rows) with { ProjectId = projectId };
        var digest = ProjectFile.Save(FileName, Capture(), null);
        var saved = ProjectFile.Read(FileName).Data;
        Assert.False(Verified(saved.Open(), "tree"));
        Assert.True(Verified(saved.Open(), "road"));
        var blocked = LooseBuild.Preview(FileName, digest, null, default);
        Assert.Equal(1, blocked.Blocked);
        Assert.Contains(blocked.Lines, l => l.Path == path && l.Blocker == "Empty DDS");
        Assert.Empty(blocked.Files);
        Assert.Throws<InvalidDataException>(() => LooseBuild.Publish(FileName, digest, null, blocked));

        open = saved.Open();
        tree = open.Rows.Single(r => r.Key == "tree");
        var repair = tree.Read(project.Root, 2);
        open.Review.Override("tree", path, new Decision("Exception", repair.Source, repair.Maps[path],
            BaselineHash: tree.Read(project.Root, 0).Hash(path)));
        digest = ProjectFile.Save(FileName, Capture(), digest);
        var plan = LooseBuild.Preview(FileName, digest, null, default);
        Assert.Equal(0, plan.Blocked);
        Assert.Equal(path, Assert.Single(plan.Files).Path);
        var payload = LooseBuild.Publish(FileName, digest, null, plan);
        Assert.Equal("replacement", File.ReadAllText(Path.Combine(payload, path)));
    }

    private (ProjectData Data, string Digest) BuildProject()
    {
        File.WriteAllText(Path.Combine(home, "A", "tree.dds"), "new color");
        File.WriteAllText(Path.Combine(home, "A", "tree_g.dds"), "optional glow");
        var open = project.Open();
        var tree = open.Rows.Single(r => r.Key == "tree");
        open.Review.Pick("tree", tree.Read(project.Root, 1), tree.Read(project.Root, 0), 2);
        var data = ProjectData.Capture(project.Name, project.Root, false, open.Sources, open.Inputs,
            open.Review.Snapshot, project.View, 2, open.Rows) with { ProjectId = Guid.NewGuid() };
        return (data, ProjectFile.Save(FileName, data, null));
    }

    private sealed class Step(Action<int> callback) : IProgress<int>
    {
        public void Report(int value) => callback(value);
    }

    [Fact]
    public void RebuildUsesOriginalSourceAndRemovesClearedFiles()
    {
        var (data, digest) = BuildProject();
        var plan = LooseBuild.Preview(FileName, digest, null, default);
        Assert.Equal(2, plan.Files.Length);
        Assert.Contains(plan.Files, l => l.Role == "glow" && l.Dependency.Contains("Optional"));
        var folder = LooseBuild.Publish(FileName, digest, null, plan);
        Assert.Equal("new color", File.ReadAllText(Path.Combine(folder, "tree.dds")));
        Assert.False(File.Exists(Path.Combine(folder, "manifest.json")));
        foreach (var file in plan.Files)
            File.Copy(Path.Combine(folder, file.Path), Path.Combine(project.Root, file.Path), true);
        var masked = LooseBuild.Preview(FileName, digest, null, default);
        Assert.Equal(2, masked.Files.Length);
        Assert.All(masked.Files, f => Assert.Equal(data.Sources[0].Key, f.Source));
        File.WriteAllText(Path.Combine(home, "A", "tree.dds"), "changed");
        var changed = LooseBuild.Preview(FileName, digest, null, default);
        Assert.Equal(1, changed.Blocked);
        Assert.Empty(changed.Files);
        Assert.ThrowsAny<IOException>(() => LooseBuild.Publish(FileName, digest, null, masked));
        Assert.Equal("new color", File.ReadAllText(Path.Combine(folder, "tree.dds")));
        data.Choices.Remove("tree");
        var cleared = ProjectFile.Save(FileName, data, digest);
        LooseBuild.Publish(FileName, cleared, null, LooseBuild.Preview(FileName, cleared, null, default));
        Assert.Empty(Directory.GetFileSystemEntries(folder));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void InterruptedOrFailedCopyPreservesLastBuild(bool cancel)
    {
        var (data, digest) = BuildProject();
        var folder = LooseBuild.Publish(FileName, digest, null, LooseBuild.Preview(FileName, digest, null, default));
        var plan = LooseBuild.Preview(FileName, digest, null, default);
        using var job = new CancellationTokenSource();
        var progress = new Step(n =>
        {
            if (cancel) job.Cancel();
            else File.Delete(Path.Combine(home, "A", "tree_g.dds"));
        });
        void Build() => LooseBuild.Publish(FileName, digest, null, plan, job.Token, progress);
        if (cancel) Assert.Throws<OperationCanceledException>(Build);
        else Assert.Throws<IOException>(Build);
        Assert.Equal(plan.Prior!.BuildId, LooseBuild.Previous(FileName, data, null)!.BuildId);
        Assert.Equal("optional glow", File.ReadAllText(Path.Combine(folder, "tree_g.dds")));
    }

    [Fact]
    public void NeverReplaceUnownedOrEditedFolders()
    {
        var (data, digest) = BuildProject();
        var plan = LooseBuild.Preview(FileName, digest, null, default);
        var folder = Directory.CreateDirectory(LooseBuild.Folder(FileName));
        Assert.Throws<ArgumentException>(() => LooseBuild.Publish(FileName, digest, null, plan));
        folder.Delete();
        string payload = LooseBuild.Publish(FileName, digest, null, plan);
        Assert.Throws<InvalidDataException>(() => LooseBuild.Previous(FileName, data with { ProjectId = Guid.NewGuid() }, null));
        var extra = Path.Combine(payload, "private.txt");
        File.WriteAllText(extra, "preserve");
        Assert.Throws<InvalidDataException>(() => LooseBuild.Preview(FileName, digest, null, default));
        Assert.Equal("preserve", File.ReadAllText(extra));
        File.Delete(extra);
        File.WriteAllText(Path.Combine(payload, "tree.dds"), "externally edited");
        Assert.Throws<InvalidDataException>(() => LooseBuild.Previous(FileName, data, null));
    }


    [Fact]
    public void ChangedRoadBlocksOnlyThatSetAndClearingItRetainsTheOtherMaps()
    {
        var (data, digest) = BuildProject();
        var open = data.Open();
        File.WriteAllText(Path.Combine(home, "A", "road.dds"), "new road");
        open.Review.ToggleLock("road");
        var road = open.Rows.Single(r => r.Key == "road");
        open.Review.Pick("road", road.Read(data.Root, 1), road.Read(data.Root, 0), 3);
        var revised = ProjectData.Capture(data.Name, data.Root, false, open.Sources, open.Inputs,
            open.Review.Snapshot, data.View, 3, open.Rows) with { ProjectId = data.ProjectId };
        digest = ProjectFile.Save(FileName, revised, digest);
        var first = LooseBuild.Preview(FileName, digest, null, default);
        Assert.Equal(3, first.Files.Length);
        var folder = LooseBuild.Publish(FileName, digest, null, first);
        File.WriteAllText(Path.Combine(home, "B", Normal), "new normal");
        var blocked = LooseBuild.Preview(FileName, digest, null, default);
        Assert.Equal(1, blocked.Blocked);
        Assert.Equal(2, blocked.Files.Length);
        Assert.All(blocked.Files, f => Assert.Equal("tree", f.Set));
        Assert.True(File.Exists(Path.Combine(folder, "road.dds")));
        revised.Choices.Remove("road");
        digest = ProjectFile.Save(FileName, revised, digest);
        LooseBuild.Publish(FileName, digest, null, LooseBuild.Preview(FileName, digest, null, default));
        Assert.False(File.Exists(Path.Combine(folder, "road.dds")));
        Assert.Equal("optional glow", File.ReadAllText(Path.Combine(folder, "tree_g.dds")));
    }

    [Fact]
    public void CheckNewMembershipBetweenPreviewAndBuildAndGuardOutputTrees()
    {
        var (data, digest) = BuildProject();
        var original = LooseBuild.Preview(FileName, digest, null, default);
        File.WriteAllText(Path.Combine(home, "A", "tree_m.dds"), "late mask");
        Assert.Throws<IOException>(() => LooseBuild.Publish(FileName, digest, null, original));
        Assert.False(Directory.Exists(LooseBuild.Folder(FileName)));
        var nested = Directory.CreateDirectory(Path.Combine(LooseBuild.Folder(FileName), "extra"));
        Assert.Throws<ArgumentException>(() => ProjectFile.Save(Path.Combine(nested.FullName, "x.anima.json"), data, null));
    }

    private (ProjectData Data, string Digest, string Payload) EnableNormal(bool keep)
    {
        File.WriteAllText(Path.Combine(home, "B", Normal), "approved normal");
        var open = project.Open();
        var row = open.Rows.Single(r => r.Key == "road");
        var baseline = row.Read(project.Root, 0);
        open.Review.ToggleLock(row.Key);
        if (keep) open.Review.Pick(row.Key, baseline, baseline, 2);
        var donor = row.Read(project.Root, 2);
        open.Review.Override(row.Key, Normal, new Decision("Exception", donor.Source, donor.Maps[Normal],
            BaselineHash: baseline.Hash(Normal)));
        var data = ProjectData.Capture("Roads", project.Root, false, open.Sources, open.Inputs,
            open.Review.Snapshot, project.View, 2, open.Rows) with { ProjectId = Guid.NewGuid() };
        var digest = ProjectFile.Save(FileName, data, null);
        var first = LooseBuild.Preview(FileName, digest, null, default);
        Assert.Equal(Normal, Assert.Single(first.Files).Path);
        var payload = LooseBuild.Publish(FileName, digest, null, first);
        File.Copy(Path.Combine(payload, Normal), Path.Combine(data.Root, Normal), true);
        return (data, digest, payload);
    }

    [Fact]
    public void MaskedCurrentCannotReplaceTheApprovedNormal()
    {
        var (data, digest, payload) = EnableNormal(false);
        var plan = LooseBuild.Preview(FileName, digest, null, default);
        var row = plan.Project.Rows.Single(r => r.Key == "road");
        var live = row.Results[0];
        Assert.True(row.MasksCurrent(live, Normal));
        Assert.True(row.MasksCurrent(live, null));
        Assert.False(row.MasksCurrent(live, row.Base));
        Assert.Equal(data.Sources[1].Key, Assert.Single(plan.Files).Source);

        // An older project could have saved Use map from the visible output.
        data.Choices["road"].Exceptions[Normal] = new MapOverride(Guid.Empty,
            MapProof.From(live.Maps[Normal]), live.Hash(Normal));
        digest = ProjectFile.Save(FileName, data, digest);
        var blocked = LooseBuild.Preview(FileName, digest, null, default);
        Assert.Equal(1, blocked.Blocked);
        Assert.Empty(blocked.Files);
        Assert.Contains(blocked.Lines, line => line.Blocker == "Disable previous output and review baseline");
        Assert.Throws<InvalidDataException>(() => LooseBuild.Publish(FileName, digest, null, blocked));
        Assert.Equal("approved normal", File.ReadAllText(Path.Combine(payload, Normal)));
    }

    [Fact]
    public void KeptBaseWithCustomNormalSurvivesRestartAndRebuild()
    {
        var (data, digest, payload) = EnableNormal(true);
        var plan = LooseBuild.Preview(FileName, digest, null, default);
        var row = plan.Project.Rows.Single(r => r.Key == "road");
        var pick = plan.Project.Review.Get(row.Key)!;
        Assert.Equal("Kept", pick.Action);
        Assert.True(row.Resolved(pick));
        Assert.Equal(0, plan.Blocked);
        Assert.Equal(data.Sources[1].Key, Assert.Single(plan.Files).Source);
        LooseBuild.Publish(FileName, digest, null, plan);
        Assert.Equal("approved normal", File.ReadAllText(Path.Combine(payload, Normal)));
        Assert.False(File.Exists(Path.Combine(payload, row.Base)));
        File.WriteAllText(Path.Combine(data.Root, row.Base), "unrelated baseline edit");
        Assert.Equal(1, LooseBuild.Preview(FileName, digest, null, default).Blocked);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReindexChecksPreviousOwnershipAndBytes(bool add)
    {
        var (data, _, payload) = EnableNormal(false);
        var open = data.Open();
        var sources = add ? open.Sources.Concat(TextureSource.Index([new Candidate(
            Directory.CreateDirectory(Path.Combine(home, "Added")).FullName)], open.Sources.Count)).ToList()
            : TextureSource.Refresh(open.Inputs, open.Sources);
        ProjectData.Identify(sources);
        TextureSet Reindex(Guid owner)
        {
            var rows = ProjectData.Group(sources, open.Review.Snapshot);
            LooseBuild.AttachForReview(rows, FileName, owner, data.Root, null);
            var row = rows.Single(r => r.Key == "road");
            foreach (var bundle in row.Revalidate(data.Root, open.Review.Get(row.Key)!)) row.Accept(bundle);
            return row;
        }
        Assert.True(Reindex(data.ProjectId).Resolved(open.Review.Get("road")!));
        Assert.Empty(Reindex(Guid.NewGuid()).PreviousOutput);
        File.WriteAllText(Path.Combine(payload, Normal), "foreign bytes");
        Assert.True(Reindex(data.ProjectId).Stale(open.Review.Get("road")));
    }

    [Fact]
    public void LargeCompanionStreamsToVerifiedOutputWithoutLiftingPreviewLimit()
    {
        const long length = 128L * 1024 * 1024 + 17;
        string path = Path.Combine(home, "A", "tree_n.dds");
        using (var file = File.Create(path))
        {
            file.Position = length - 1;
            file.WriteByte(99);
        }
        var (data, digest) = BuildProject();
        var plan = LooseBuild.Preview(FileName, digest, null, default);
        var source = plan.Project.Sources.Single(s => s.Provider.Reference == data.Sources[0].Key);
        Assert.Equal("read-error", source.Lookup("tree_n.dds", _ => { }).Status);
        var preview = Viewer.Preview.Load("tree_n.dds", home, source, length);
        Assert.Null(preview.Image);
        Assert.Contains("128 MiB", preview.Detail);
        Assert.NotNull(preview.Sample.Sha256);
        Assert.Equal(source.Lookup("tree_n.dds").Sha256, preview.Sample.Sha256);
        var payload = LooseBuild.Publish(FileName, digest, null, plan);
        using var actual = File.OpenRead(Path.Combine(payload, "tree_n.dds"));
        Assert.Equal(length, actual.Length);
        Assert.Equal(preview.Sample.Sha256, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(actual)));

        File.WriteAllText(path, "replacement");
        var changed = Viewer.Preview.Load("tree_n.dds", home, source, length);
        Assert.NotNull(changed.Sample.Sha256);
        Assert.NotEqual(preview.Sample.Sha256, changed.Sample.Sha256);
    }
}
