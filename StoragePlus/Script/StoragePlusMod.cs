using CoreLib;
using CoreLib.Submodule.Entity;
using CoreLib.Submodule.TileSet;
using CoreLib.Submodule.UserInterface;
using CoreLib.Util.Extension;
using PugMod;
using Unity.Entities;
using UnityEngine;
using Logger = CoreLib.Util.Logger;

public class StoragePlusMod : IMod
{
    public const string VERSION = "1.0.0-ck1.3-local";
    public const string MOD_ID = "StoragePlus";

    internal static Logger Log = new("Storage Plus");
    internal static LoadedMod ModInfo { get; private set; }
    internal static string ModDirectory { get; private set; }
    
    public void EarlyInit()
    {
        Log.LogInfo($"Mod version: {VERSION}");
        CoreLibMod.LoadSubmodule(
            typeof(UserInterfaceModule),
            typeof(EntityModule),
            typeof(TileSetModule));

        var modInfo = this.GetModInfo();
        if (modInfo == null)
        {
            Log.LogError("Failed to load Storage Plus mod: mod metadata not found!");
            return;
        }

        ModInfo = modInfo;
        ModDirectory = API.ModLoader.GetDirectory(modInfo.ModId);
        StorageTilesetPatch.Initialize(modInfo.Assets);
        API.ModLoader.ApplyHarmonyPatch(modInfo.ModId, typeof(StorageTilesetPatch));
        ModPlaceableObjectConversionPatch.Reset();
        API.ModLoader.ApplyHarmonyPatch(modInfo.ModId, typeof(ModPlaceableObjectConversionPatch));
        API.ModLoader.ApplyHarmonyPatch(modInfo.ModId, typeof(StoragePipeMaterialPatch));
        API.Authoring.OnObjectTypeAdded += AddRootWorkbenchRecipe;
        //modInfo.TryLoadBurstAssembly();

        Log.LogInfo("Mod loaded successfully");
    }

    public void Init()
    {
    }

    public void Shutdown()
    {
        API.Authoring.OnObjectTypeAdded -= AddRootWorkbenchRecipe;
        StorageTilesetPatch.Reset();
    }

    private static void AddRootWorkbenchRecipe(Entity entity, GameObject authoring, EntityManager entityManager)
    {
        if (authoring.GetEntityObjectID() != ObjectID.Player ||
            !entityManager.HasBuffer<CanCraftObjectsBuffer>(entity))
        {
            return;
        }

        // CoreLib also adds this recipe to the authoring data, but this event runs after conversion.
        var workbenchID = API.Authoring.GetObjectID("CoreLib:RootModWorkbench$$0");
        if (workbenchID == ObjectID.None)
        {
            return;
        }

        var recipes = entityManager.GetBuffer<CanCraftObjectsBuffer>(entity);
        foreach (var recipe in recipes)
        {
            if (recipe.objectID == workbenchID)
            {
                return;
            }
        }

        recipes.Add(new CanCraftObjectsBuffer { objectID = workbenchID, amount = 1 });
        Log.LogInfo($"Added the missing Root Workbench recipe to the player in {entityManager.World.Name}.");
    }

    public void ModObjectLoaded(Object obj)
    {
        if (obj is not GameObject go) return;

        SpriteObjectMaterialSwap.Apply(go);
        UserInterfaceModule.RegisterModUI(go);
    }

    public void Update()
    {
    }
}
