using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

/// <summary>
/// Heavily based on BehaviorHarvest, but not descended from it because it does some things we don't want.
/// Instead, just copy most of its code.
/// </summary>
[DocumentAsJson]
public class BlockBehaviorCropHarvestable : BlockBehavior
{ 
    /// <summary>
    /// The amount of time, in seconds, it takes to harvest this crop.
    /// </summary>
    [DocumentAsJson("Recommended", "0")]
    float harvestTime;

    /// <summary>
    /// The block to replace this one after it is harvested.
    /// </summary>
    [DocumentAsJson("Optional", "None")]
    AssetLocation? harvestedBlockCode;

    [DocumentAsJson("Optional", "False", false)]
    private bool exchangeBlock;
    
    /// <summary>
    /// The sound to play whilst the crop is being harvested.
    /// </summary>
    [DocumentAsJson("Optional", "sounds/block/leafy-picking")]
    public AssetLocation? harvestingSound;

    /// <summary>
    /// The block required to harvest the crop.
    /// </summary>
    [DocumentAsJson("Optional", "None")]
    public EnumTool? Tool;
    
    private Block? harvestedBlock;
    
    /// <summary>
    /// The code to use for the interaction help of this block.
    /// </summary>
    [DocumentAsJson("Optional", "blockhelp-harvetable-harvest")]
    string interactionHelpCode = "blockhelp-harvetable-harvest";

    /// <summary>
    ///  The item codes of the drops that will be given to the player when a harvest isn't the final one. This allows for crop damage to affect drops via BlockEntityFarmland while filtering for drops we don't want until the end, such as seeds.
    /// </summary>
    string[] itemCodes;

    /// <summary>
    /// Growth stage to reset to after harvest.
    /// </summary>
    string resetGrowthStage;

    private ItemStack[] harvestedStacks;

    public BlockBehaviorCropHarvestable(Block block) : base(block)
    {
    }

    public override void Initialize(JsonObject properties)
    {
        base.Initialize(properties);

        interactionHelpCode = properties["interactionHelpCode"].AsString("blockhelp-harvetable-harvest");
        harvestTime = properties["harvestTime"].AsFloat(0);
        Tool = properties["tool"].AsObject<EnumTool?>(null);

        string? code = properties["harvestingSound"].AsString("game:sounds/block/leafy-picking");
        if (code != null) {
            harvestingSound = AssetLocation.Create(code, block.Code.Domain);
        }

        itemCodes = properties["itemCodes"].AsArray<string>();
        resetGrowthStage = properties["resetGrowthStage"].AsString();
        exchangeBlock = properties["exchangeBlock"].AsBool(false);

        harvestedBlockCode = block.CodeWithParts(resetGrowthStage);
    }

    public override void OnLoaded(ICoreAPI api)
    {
        base.OnLoaded(api);
        harvestedBlock = api.World.GetBlock(harvestedBlockCode);
        if (harvestedBlock == null)
        {
        api.World.Logger.Warning("Unable to resolve harvested block code '{0}' for block {1}. Will ignore.", harvestedBlockCode, block.Code);
        }
    }

    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handling)
    {
        UpdateHarvestableStacks(world, byPlayer, blockSel.Position, true);
        if (Tool.HasValue && byPlayer.InventoryManager.ActiveTool != Tool)
        {
            return false;
        }

        if (!world.Claims.TryAccess(byPlayer, blockSel.Position, EnumBlockAccessFlags.Use))
        {
            return false;
        }

        handling = EnumHandling.PreventDefault;
        if (harvestedStacks != null)
        {
            world.PlaySoundAt(harvestingSound, blockSel.Position, 0.0, byPlayer);
            return true;
        }

        return false;
    }

  public override bool OnBlockInteractStep(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handled)
  {
    if (Tool.HasValue && byPlayer.InventoryManager.ActiveTool != Tool)
    {
      return false;
    }

    if (blockSel == null)
    {
      return false;
    }

    handled = EnumHandling.PreventDefault;
    (byPlayer as IClientPlayer)?.TriggerFpAnimation(EnumHandInteract.HeldItemAttack);
    if (world.Rand.NextDouble() < 0.05)
    {
      world.PlaySoundAt(harvestingSound, blockSel.Position, 0.0, byPlayer);
    }

    if (world.Side == EnumAppSide.Client && world.Rand.NextDouble() < 0.25)
    {
      if (harvestedStacks != null)
      {
        world.SpawnCubeParticles(blockSel.Position.ToVec3d().Add(blockSel.HitPosition), harvestedStacks[0], 0.25f, 1, 0.5f, byPlayer, new Vec3f(0f, 1f, 0f));
      }
    }

    if (world.Side != EnumAppSide.Client)
    {
      return secondsUsed < harvestTime;
    }

    handled = EnumHandling.Handled;

    return true;
  }

    public override void OnBlockInteractStop(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handled)
    {
        BlockEntityBehaviorMultiHarvestFarmland bebmultiharvestfarmland = (world.BlockAccessor.GetBlockEntity(blockSel.Position.DownCopy()) as BlockEntityFarmland)?
                                                                            .GetBehavior<BlockEntityBehaviorMultiHarvestFarmland>();
        if (bebmultiharvestfarmland == null) 
        {
            world.Logger.Debug("Warning: could not find BlockEntityBehaviorMultiHarvestFarmland for block {0}", block.Code);
            return;
        }
        
        // Tell multi-harvest behavior to subtact harvest count
        bebmultiharvestfarmland.DecrementHarvestCount();
        handled = EnumHandling.Handled;

        if (bebmultiharvestfarmland.RemainingHarvests > 0)
        {
            // Still have harvests left
            UpdateHarvestableStacks(world, byPlayer, blockSel.Position, true);
            GiveHarvest(world, byPlayer, blockSel);


            // Re-plant
            Block nextBlock = world.GetBlock(block.CodeWithParts(resetGrowthStage));
            exchangeBlock = false;
            if (nextBlock is null)
            {
                world.Logger.Debug("Warning: missing crop stage {0} for harvestable crop {1}", resetGrowthStage, block.Code);
                return;
            }
            if (exchangeBlock)
            {
                world.BlockAccessor.ExchangeBlock(nextBlock.BlockId, blockSel.Position);
            } else
            {
                world.BlockAccessor.SetBlock(nextBlock.BlockId, blockSel.Position);
            }
        } else
        {
            // final harvest
            UpdateHarvestableStacks(world, byPlayer, blockSel.Position, false);
            GiveHarvest(world, byPlayer, blockSel);
            world.BlockAccessor.BreakBlock(blockSel.Position, null, 0); // 0 drops multiplier since we already gave the drops via harvest
        }
        
        world.Logger.Debug("Completed a harvest");
    }

    public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer, ref EnumHandling handled)
    {
        bool notProtected = GetNotProtected(world, selection);

        if (notProtected) return
        [
                new WorldInteraction()
                {
                    ActionLangCode = interactionHelpCode,
                    MouseButton = EnumMouseButton.Right,
                    Itemstacks = Tool == null ? null : ObjectCacheUtil.GetToolStacks(world.Api, (EnumTool)Tool)
                }
        ];
        return base.GetPlacedBlockInteractionHelp(world, selection, forPlayer, ref handled);
    }

    public override int GetPlacedBlockInteractionHelpCount(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer, ref EnumHandling handled)
    {
        bool notProtected = GetNotProtected(world, selection);

        return notProtected ? 1 : 0;
    }

    private bool GetNotProtected(IWorldAccessor world, BlockSelection selection)
    {
        bool notProtected = true;

        if (world.Claims != null && world is IClientWorldAccessor clientWorld && clientWorld.Player?.WorldData.CurrentGameMode == EnumGameMode.Survival)
        {
            EnumWorldAccessResponse resp = world.Claims.TestAccess(clientWorld.Player, selection.Position, EnumBlockAccessFlags.Use);
            if (resp != EnumWorldAccessResponse.Granted) notProtected = false;
        }

        return notProtected;
    }

/// <summary>
/// Puts the harvested items in the player's inventory.
/// </summary>
/// <param name="world"></param>
/// <param name="byPlayer"></param>
/// <param name="blockSel"></param>
    private void GiveHarvest (IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
    {
        harvestedStacks.Foreach(harvestedStack =>
        {
            ItemStack? stack = harvestedStack;
            if (stack == null) {
                return;
            }
            var origStack = stack.Clone();
            var quantity = stack.StackSize;
            if (!byPlayer.InventoryManager.TryGiveItemstack(stack))
            {
                world.SpawnItemEntity(stack, blockSel.Position);
            }
            world.Logger.Audit("{0} Took {1}x{2} from {3} at {4}.",
                byPlayer.PlayerName,
                quantity,
                stack.Collectible.Code,
                block.Code,
                blockSel.Position
            );

            TreeAttribute tree = new TreeAttribute();
            tree["itemstack"] = new ItemstackAttribute(origStack.Clone());
            tree["byentityid"] = new LongAttribute(byPlayer.Entity.EntityId);
        });
    }

/// <summary>
/// Calculates what the harvest should give. The final harvest will drop anything that breaking the block would, but all the others will drop whatever is defined in itemCodes.
/// </summary>
/// <param name="world"></param>
/// <param name="player"></param>
/// <param name="position"></param>
/// <param name="harvestDropsOnly">True if this is the final harvest and we should drop everything.</param>
    private void UpdateHarvestableStacks(IWorldAccessor world, IPlayer player, BlockPos position, bool harvestDropsOnly)
    {
        List<ItemStack> items = block.GetDrops(world, position, player).ToList();
        if (harvestDropsOnly)
        {
            items = [.. items.Where(itemStack => itemCodes.Contains(itemStack.ToString().Split(':')[1]))];
        }
        harvestedStacks = [.. items];
    }

}