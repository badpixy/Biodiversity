using System;
using Vintagestory.API;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.GameContent;

[DocumentAsJson]
public class BlockEntityBehaviorMultiHarvestFarmland : BlockEntityBehavior
{
	/// <summary>
	/// Number of harvests left. When it hits 0, the crop block breaks.
	/// </summary>
	public int RemainingHarvests;

	/// <summary>
	/// Number of harvests to start with.
	/// </summary>
	public int MaxHarvests;

	bool hasCrop = false;

	BlockEntityFarmland befarmland;

	public BlockEntityBehaviorMultiHarvestFarmland(BlockEntity blockentity) : base(blockentity)
	{
		ArgumentNullException.ThrowIfNull(blockentity);
		befarmland = blockentity as BlockEntityFarmland;
	}

	public override void Initialize(ICoreAPI api, JsonObject properties)
  {
    base.Initialize(api, properties);
  }

	public override void ToTreeAttributes(ITreeAttribute tree)
	{
		base.ToTreeAttributes(tree);
		tree.SetInt("remainingHarvests", RemainingHarvests);
		tree.SetInt("maxHarvests", MaxHarvests);
		tree.SetBool("hasCrop", hasCrop);
	}

	public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve)
	{
		base.FromTreeAttributes(tree, worldAccessForResolve);
		RemainingHarvests = tree.GetInt("remainingHarvests");
		MaxHarvests = tree.GetInt("maxHarvests");
		hasCrop = tree.GetBool("hasCrop");
	}

	/// <summary>
	/// Called when a crop is planted.
	/// This technically happens whenever a harvest occurs, as the crop replaces itself with an earlier stage, so this behavior keeps track of whether it's actually a new crop or not.
	/// </summary>
	public void OnMultiHarvestCropPlanted()
	{
		if (!hasCrop)
		{
			MaxHarvests = (befarmland.GetCrop() as BlockMultiHarvestCrop).MaxHarvests;

			RemainingHarvests = MaxHarvests;
			hasCrop = true;
			Blockentity.MarkDirty(true);
		}
	}

	/// <summary>
	/// Called when a crop is harvested.
	/// </summary>
	public void DecrementHarvestCount()
	{
		RemainingHarvests -= 1;
		Blockentity.MarkDirty(true);
	}

	/// <summary>
	/// Called when the crop is removed, either by breaking or by being harvested for the final time.
	/// </summary>
	public void Reset()
	{
		hasCrop = false;
		Blockentity.MarkDirty(true);
	}
}