using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.GameContent;

// This is mostly for communicating with the farmland, because Block doesn't have a position property
public class BlockEntityMultiHarvestCrop : BlockEntity {

  BlockEntity befarmland;

  public override void Initialize(ICoreAPI api)
  {
    base.Initialize(api);

    befarmland = api.World.BlockAccessor.GetBlockEntity(Pos.DownCopy());

    if (befarmland is null)
    {
      api.World.Logger.Warning(Lang.Get("Crop {0} planted on null block", Block.Code));
    } else
    {
      // Tell BlockEntityBehaviorMultiHarvestFarmland we are planted
      befarmland.GetBehavior<BlockEntityBehaviorMultiHarvestFarmland>()?.OnMultiHarvestCropPlanted();
    }
  }
}