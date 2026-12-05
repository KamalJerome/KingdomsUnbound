using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingdoms;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class KingdomPlayModeTests
{
    const string StarterPath = "Assets/Kingdoms/StarterKingdom.unity";
    const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    Scene scene;
    KingdomGame game;
    KingdomHud hud;
    Transform canvas;
    string saveFolder;

    [UnitySetUp]
    public IEnumerator OpenIsolatedKingdom()
    {
        SceneManager.sceneLoaded += CaptureGame;
        yield return SceneManager.LoadSceneAsync(StarterPath, LoadSceneMode.Additive);
        SceneManager.sceneLoaded -= CaptureGame;
        Assert.That(game, Is.Not.Null, "Starter Kingdom must contain a KingdomGame.");
        hud = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<KingdomHud>()).Single();
        saveFolder = Path.Combine(Path.GetTempPath(), $"kingdom-play-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(saveFolder);
        WriteField(game, "save", new KingdomSave(Path.Combine(saveFolder, "kingdom.json")));
        Invoke(game, "ShowSettlement", new Settlement(game.Catalog));
        hud.Initialize(game);
        canvas = hud.GetComponentInParent<Canvas>().transform;
        yield return null;
    }

    void CaptureGame(Scene loaded, LoadSceneMode mode)
    {
        if (loaded.path != StarterPath) return;
        scene = loaded;
        game = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<KingdomGame>()).Single();
        game.enabled = false;
    }

    [UnityTearDown]
    public IEnumerator CloseIsolatedKingdom()
    {
        SceneManager.sceneLoaded -= CaptureGame;
        if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        if (saveFolder != null && Directory.Exists(saveFolder)) Directory.Delete(saveFolder, true);
        game = null;
    }

    [UnityTest]
    public IEnumerator FirstRunCanOpenResourcesAndCommitASnappedBuilding()
    {
        var journal = canvas.Find("Quest Journal");
        Assert.That(journal.gameObject.activeInHierarchy, Is.True, "The starter journal should open on the first tutorial.");
        var action = journal.GetComponentsInChildren<Button>().Single(button =>
            button.GetComponentInChildren<TextMeshProUGUI>()?.text == "Open Resources");
        action.onClick.Invoke();
        var toolbar = (RectTransform)canvas.Find("Toolbar");
        Canvas.ForceUpdateCanvases();
        Assert.That(hud.Covers(RectTransformUtility.WorldToScreenPoint(null, toolbar.TransformPoint(toolbar.rect.center))), Is.True);
        var card = canvas.Find("Build Catalog/Card Strip/Building Cards/Lumberyard Card").GetComponent<Button>();
        Assert.That(card.interactable, Is.True);
        card.onClick.Invoke();
        Assert.That(game.IsPreviewing, Is.True);
        Assert.That(ReadField(game, "turn"), Is.EqualTo(2));
        game.Rotate(1);
        Assert.That(ReadField(game, "turn"), Is.EqualTo(3));
        var yard = game.Catalog.buildings.Single(item => item.id == "lumberyard");
        var cell = new Vector2Int(14, 0);
        var views = ReadField(game, "views");
        Invoke(views, "DrawPreview", yard, 1, cell, 3, true);
        var ghost = (GameObject)ReadField(views, "ghost");
        Assert.That(ghost.activeInHierarchy, Is.True);
        Assert.That(Quaternion.Angle(ghost.transform.rotation, Quaternion.Euler(0, 270, 0) * yard.Model(1).transform.rotation), Is.LessThan(.01f));
        Invoke(game, "CommitPreview", cell);
        Assert.That(game.IsPreviewing, Is.False);
        Assert.That(game.Selected.Definition, Is.EqualTo(yard));
        Assert.That(game.Selected.Anchor, Is.EqualTo(cell));
        Assert.That(game.Selected.Turn, Is.EqualTo(3));
        Assert.That(hud.GetComponents<AudioSource>().Single(source => source.loop).clip.samples, Is.GreaterThan(0));
        yield return null;
    }

    [UnityTest]
    public IEnumerator UpgradeConfirmationShowsTheNextTierAndReplacesItsVisual()
    {
        hud.ClosePanel();
        var house = game.State.Buildings.Single(item => item.Definition.id == "house");
        while (house.Level < 3)
        {
            Assert.That(game.State.Upgrade(house, game.State.SimulatedAt), Is.Null);
            game.State.Advance(house.ReadyAt);
            Invoke(game, "SyncCompleted");
        }
        game.Select(house);
        var inspector = canvas.Find("Building Inspector");
        var button = inspector.Find("Upgrade").GetComponent<Button>();
        button.onClick.Invoke();
        var appearance = inspector.Find("Upgrade Appearance");
        Assert.That(appearance.gameObject.activeInHierarchy, Is.True);
        Assert.That(appearance.Find("Next Appearance").GetComponent<RawImage>().texture, Is.SameAs(house.Definition.heroPreviews[1]));
        var id = house.Id;
        var position = house.Anchor;
        button.onClick.Invoke();
        Assert.That(house.PendingLevel, Is.EqualTo(4));
        game.State.Advance(house.ReadyAt);
        Invoke(game, "SyncCompleted");
        Assert.That(house.Level, Is.EqualTo(4));
        Assert.That(house.Id, Is.EqualTo(id));
        Assert.That(house.Anchor, Is.EqualTo(position));
        yield return null;
        var viewRoot = game.transform.Find("Placed Buildings/House");
        Assert.That(viewRoot, Is.Not.Null);
        Assert.That(viewRoot.GetComponentsInChildren<MeshFilter>().Select(part => part.sharedMesh)
            .Intersect(house.Definition.Model(4).GetComponentsInChildren<MeshFilter>().Select(part => part.sharedMesh)).Any(), Is.True);
    }

    [UnityTest]
    public IEnumerator CameraOrbitRemainsInsideValleyAtExtremeTiltAndZoom()
    {
        var camera = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<KingdomCamera>()).Single();
        var clamp = typeof(KingdomTerrain).GetMethod("ClampFocus", BindingFlags.Static | BindingFlags.NonPublic);
        foreach (float pitch in new[] { 10f, 23f, 80f, 89f })
        foreach (float heading in new[] { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f })
        foreach (float distance in new[] { 1f, 25f, 100f })
        {
            var target = Quaternion.Euler(0, heading, 0) * new Vector3(0, 0, 80) + new Vector3(10, 0, 10);
            WriteField(camera, "focus", target);
            WriteField(camera, "targetFocus", target);
            WriteField(camera, "pitch", pitch);
            WriteField(camera, "targetPitch", pitch);
            WriteField(camera, "yaw", heading);
            WriteField(camera, "targetYaw", heading);
            WriteField(camera, "distance", distance);
            WriteField(camera, "targetDistance", distance);
            camera.Drive(true);
            var point = camera.transform.position;
            point.y = 0;
            var inside = (Vector3)clamp.Invoke(null, new object[] { point, Vector3.zero, 0f });
            Assert.That(Vector3.Distance(point, inside), Is.LessThan(.01f), $"Yaw {heading}, tilt {pitch}, distance {distance}");
            Assert.That(camera.transform.position.y, Is.GreaterThan(0));
        }
        yield return null;
    }

    static object ReadField(object target, string name) => target.GetType().GetField(name, PrivateInstance).GetValue(target);
    static void WriteField(object target, string name, object value) => target.GetType().GetField(name, PrivateInstance).SetValue(target, value);
    static object Invoke(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(target, args);
}
