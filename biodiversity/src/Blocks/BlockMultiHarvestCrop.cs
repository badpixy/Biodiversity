
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;


public class BlockMultiHarvestCrop : BlockCrop {
    public int MaxHarvests = 3;

  public override void OnLoaded(ICoreAPI api)
  {
    base.OnLoaded(api);
    MaxHarvests = (Attributes?["maxHarvests"] != null) ? Attributes["maxHarvests"].AsInt(MaxHarvests) : MaxHarvests;
  }

    public override void OnBlockBroken(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1)
    {
        BlockEntity blockEntity = world.BlockAccessor.GetBlockEntity(pos.DownCopy());
        if (blockEntity is BlockEntityFarmland)
        {
            (blockEntity as BlockEntityFarmland)?
                .GetBehavior<BlockEntityBehaviorMultiHarvestFarmland>()?
                .Reset();
            
        }
        base.OnBlockBroken(world, pos, byPlayer, dropQuantityMultiplier);
    }
    
    public override string GetPlacedBlockInfo(IWorldAccessor world, BlockPos pos, IPlayer forPlayer)
    {
        Block block = world.BlockAccessor.GetBlock(pos.DownCopy());
        if (block is BlockFarmland) {
            BlockEntityFarmland befarmland = world.BlockAccessor.GetBlockEntity(pos.DownCopy()) as BlockEntityFarmland;
            return block?.GetPlacedBlockInfo(world, pos?.DownCopy(), forPlayer) + "\n"
                + Lang.Get("Harvests left: {0}", befarmland?.GetBehavior<BlockEntityBehaviorMultiHarvestFarmland>()?.RemainingHarvests);
        }

        return
            Lang.Get("Required Nutrient: {0}", block?.CropProps?.RequiredNutrient) + "\n" +
            Lang.Get("Growth Stage: {0} / {1}", (block as BlockCrop)?.CurrentStage(), block?.CropProps?.GrowthStages)
        ;
    }


    public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer)
    {
        // BlockBehaviorCropHarvestable handles this. We don't want to also return the default "Break to Harvest" left click message.
        // The block will still be breakable and will drop what a non-multi-harvest crop would (seeds and maybe crops), similar to the old berry bushes.
        return [];
    }
}