using System;
using System.Collections.Generic;
using System.Reflection;

namespace RandomPortraitLibrary;

internal static class PoolPlan
{
	internal static readonly PoolSpec[] Pools = new PoolSpec[43]
	{
		new PoolSpec("femaleBM", "femaleBM1", "femaleBM_psrl_bm_f01", "femaleBM_psrl_bm_f02", "femaleBM_psrl_bm_f03", "femaleBM_psrl_bm_f04", "femaleBM_psrl_bm_f05", "femaleBM_psrl_bm_f06", "femaleBM_psrl_bm_f07", "femaleBM_psrl_bm_f08"),
		new PoolSpec("femaleChef@lower", "femaleChef1", "femaleChef_psrl_spacer_chef_f01", "femaleChef_psrl_spacer_chef_f02", "femaleChef_psrl_spacer_chef_f03", "femaleChef_psrl_spacer_chef_f04", "femaleChef_psrl_spacer_chef_f05", "femaleChef_psrl_spacer_chef_f06", "femaleChef_psrl_spacer_chef_f07", "femaleChef_psrl_spacer_chef_f08", "femaleChef_psrl_chef10", "femaleChef_psrl_chef08"),
		new PoolSpec("femaleChef@upper", "femaleChef1", "femaleChef_psrl_upper_chef_f01", "femaleChef_psrl_upper_chef_f02", "femaleChef_psrl_upper_chef_f03", "femaleChef_psrl_upper_chef_f04", "femaleChef_psrl_upper_chef_f05", "femaleChef_psrl_upper_chef_f06", "femaleChef_psrl_upper_chef_f07", "femaleChef_psrl_chef11"),
		new PoolSpec("femaleElder", "femaleLower1", "femaleElder_psrl_lower_elder_f01", "femaleElder_psrl_lower_elder_f02", "femaleElder_psrl_lower_elder_f03"),
		new PoolSpec("femaleEng", "femaleEng1", "femaleEng_psrl_eng06", "femaleEng_psrl_eng07", "femaleEng_psrl_eng08", "femaleEng_psrl_eng09", "femaleEng_psrl_eng10", "femaleEng_psrl_eng11"),
		new PoolSpec("femaleFarmer", "femaleFarmer1", "femaleFarmer_psrl_farmer06", "femaleFarmer_psrl_farmer07", "femaleFarmer_psrl_farmer08", "femaleFarmer_psrl_farmer09", "femaleFarmer_psrl_farmer10", "femaleFarmer_psrl_farmer11", "femaleFarmer_psrl_r02_farm_f01", "femaleFarmer_psrl_r02_farm_f02", "femaleFarmer_psrl_r02_farm_f03", "femaleFarmer_psrl_r02_farm_f04"),
		new PoolSpec("femaleLower", "femaleLower1", "femaleLower_psrl_resident_lower_02", "femaleLower_psrl_resident_lower_04", "femaleLower_psrl_resident_lower_06", "femaleLower_psrl_resident_lower_08", "femaleLower_psrl_resident_lower_10", "femaleLower_psrl_resident_lower_11", "femaleLower_psrl_resident_lower_13", "femaleLower_psrl_resident_lower_14", "femaleLower_psrl_resident_lower_16", "femaleLower_psrl_resident_lower_19", "femaleLower_psrl_r02_lower_f01", "femaleLower_psrl_r02_lower_f02", "femaleLower_psrl_r02_lower_f03", "femaleLower_psrl_resident_lower_f20"),
		new PoolSpec("femaleMerc@lower", "femaleMerc1", "femaleMerc_psrl_merc06", "femaleMerc_psrl_merc07", "femaleMerc_psrl_merc08", "femaleMerc_psrl_merc09", "femaleMerc_psrl_merc10", "femaleMerc_psrl_merc_f06", "femaleMerc_psrl_merc_f07", "femaleMerc_psrl_merc_f08"),
		new PoolSpec("femaleMerc@upper", "femaleMerc1", "femaleMerc_psrl_upper_merc_f01", "femaleMerc_psrl_upper_merc_f02", "femaleMerc_psrl_upper_merc_f03", "femaleMerc_psrl_upper_merc_f04", "femaleMerc_psrl_upper_merc_f05", "femaleMerc_psrl_upper_merc_f06", "femaleMerc_psrl_upper_merc_f07", "femaleMerc_psrl_upper_merc_f08", "femaleMerc_psrl_upper_merc_f09"),
		new PoolSpec("femaleMiner", "femaleScav1", "femaleMiner_psrl_miner_f02", "femaleMiner_psrl_miner_f03", "femaleMiner_psrl_miner_f04", "femaleMiner_psrl_miner_f05", "femaleMiner_psrl_miner_f06", "femaleMiner_psrl_miner_f07", "femaleMiner_psrl_miner_f08", "femaleMiner_psrl_miner_f09", "femaleMiner_psrl_miner_f10", "femaleMiner_psrl_miner_f01"),
		new PoolSpec("femaleRev", "femaleRev1", "femaleRev_psrl_rev_f01", "femaleRev_psrl_rev_f02", "femaleRev_psrl_rev_f03", "femaleRev_psrl_rev_f04", "femaleRev_psrl_rev_f05", "femaleRev_psrl_rev_f06"),
		new PoolSpec("femaleScav", "femaleScav1", "femaleScav_psrl_scav_f01", "femaleScav_psrl_scav_f02", "femaleScav_psrl_scav_f03", "femaleScav_psrl_scav_f04", "femaleScav_psrl_scav_f05", "femaleScav_psrl_scav_f06", "femaleScav_psrl_scav_f07", "femaleScav_psrl_scav_f08", "femaleScav_psrl_scav_f09", "femaleScav_psrl_scav_f10", "femaleScav_psrl_scav_f11", "femaleScav_psrl_scav_f12", "femaleScav_psrl_scav_f13", "femaleScav_psrl_scav_f14", "femaleScav_psrl_scav_f15", "femaleScav_psrl_scav_f16", "femaleScav_psrl_r02_scav_f01"),
		new PoolSpec("femaleSci@lower", "femaleSci1", "femaleMed_psrl_med06", "femaleMed_psrl_med08", "femaleMed_psrl_med09", "femaleMed_psrl_med10", "femaleSci_psrl_sci06", "femaleSci_psrl_mid_sci_f03", "femaleSci_psrl_lower_mid_sic_f07", "femaleSci_psrl_lower_mid_sic_f08", "femaleSci_psrl_lower_mid_sic_f09", "femaleSci_psrl_lower_mid_sic_f10", "femaleSci_psrl_lower_mid_sic_f11", "femaleSci_psrl_lower_mid_sic_f12", "femaleSci_psrl_lower_mid_sic_f13"),
		new PoolSpec("femaleSci@upper", "femaleSci1", "femaleMed_psrl_med07", "femaleSci_psrl_sci09", "femaleSci_psrl_mid_med_f01", "femaleSci_psrl_mid_med_f02", "femaleSci_psrl_mid_med_f03", "femaleSci_psrl_upper_sic_f06", "femaleSci_psrl_upper_sic_f07", "femaleSci_psrl_upper_sic_f08", "femaleSci_psrl_upper_sic_f10", "femaleSci_psrl_upper_sic_f09"),
		new PoolSpec("femaleSec", "femaleSec1", "femaleSec_psrl_sec_f01", "femaleSec_psrl_sec_f02", "femaleSec_psrl_sec_f03", "femaleSec_psrl_sec_f04", "femaleSec_psrl_sec_f05"),
		new PoolSpec("femaleUpper", "femaleUpper1", "femaleUpper_psrl_resident_upper_02", "femaleUpper_psrl_resident_upper_04", "femaleUpper_psrl_resident_upper_08", "femaleUpper_psrl_resident_upper_10", "femaleUpper_psrl_resident_upper_11", "femaleUpper_psrl_resident_upper_12", "femaleUpper_psrl_resident_upper_14", "femaleUpper_psrl_resident_upper_17", "femaleUpper_psrl_resident_upper_19", "femaleUpper_psrl_resident_upper_20", "femaleUpper_psrl_resident_upper_21", "femaleUpper_psrl_resident_upper_f14", "femaleUpper_psrl_resident_upper_f20", "femaleUpper_psrl_resident_upper_f26", "femaleUpper_psrl_resident_upper_f27", "femaleUpper_psrl_resident_upper_f37", "femaleUpper_psrl_resident_upper_f38"),
		new PoolSpec("maleBM", "maleBM1", "maleBM_psrl_bm_m01", "maleBM_psrl_bm_m02", "maleBM_psrl_bm_m03", "maleBM_psrl_bm_m04", "maleBM_psrl_bm_m05", "maleBM_psrl_bm_m06", "maleBM_psrl_bm_m07", "maleBM_psrl_bm_m08"),
		new PoolSpec("maleChef@lower", "maleChef1", "maleChef_psrl_spacer_chef_m01", "maleChef_psrl_spacer_chef_m02", "maleChef_psrl_spacer_chef_m03", "maleChef_psrl_spacer_chef_m04", "maleChef_psrl_spacer_chef_m05", "maleChef_psrl_spacer_chef_m06", "maleChef_psrl_chef01", "maleChef_psrl_chef02", "maleChef_psrl_chef04", "maleChef_psrl_chef05"),
		new PoolSpec("maleChef@upper", "maleChef1", "maleChef_psrl_upper_chef_m01", "maleChef_psrl_upper_chef_m02", "maleChef_psrl_upper_chef_m03", "maleChef_psrl_upper_chef_m04", "maleChef_psrl_upper_chef_m05", "maleChef_psrl_upper_chef_m06", "maleChef_psrl_upper_chef_m07"),
		new PoolSpec("maleElder", "maleLower1", "maleElder_psrl_lower_elder_m01", "maleElder_psrl_lower_elder_m02"),
		new PoolSpec("maleEng", "maleEng1", "maleEng_psrl_eng01", "maleEng_psrl_eng02", "maleEng_psrl_eng03", "maleEng_psrl_eng04", "maleEng_psrl_eng05"),
		new PoolSpec("maleFarmer", "maleFarmer1", "maleFarmer_psrl_farmer01", "maleFarmer_psrl_farmer02", "maleFarmer_psrl_farmer03", "maleFarmer_psrl_farmer04", "maleFarmer_psrl_farmer05", "maleFarmer_psrl_r02_farm_m01", "maleFarmer_psrl_r02_farm_m02", "maleFarmer_psrl_r02_farm_m03"),
		new PoolSpec("maleLower", "maleLower1", "maleLower_psrl_resident_lower_01", "maleLower_psrl_resident_lower_03", "maleLower_psrl_resident_lower_05", "maleLower_psrl_resident_lower_07", "maleLower_psrl_resident_lower_09", "maleLower_psrl_resident_lower_12", "maleLower_psrl_resident_lower_15", "maleLower_psrl_resident_lower_17", "maleLower_psrl_resident_lower_18", "maleLower_psrl_resident_lower_20", "maleLower_psrl_resident_lower_m11", "maleLower_psrl_resident_lower_m12", "maleLower_psrl_resident_lower_m15", "maleLower_psrl_resident_lower_m17"),
		new PoolSpec("maleMerc@lower", "maleMerc1", "maleMerc_psrl_merc01", "maleMerc_psrl_merc02", "maleMerc_psrl_merc03", "maleMerc_psrl_merc04", "maleMerc_psrl_merc05", "maleMerc_psrl_merc_m06", "maleMerc_psrl_merc_m07"),
		new PoolSpec("maleMerc@upper", "maleMerc1", "maleMerc_psrl_upper_merc_m01", "maleMerc_psrl_upper_merc_m02", "maleMerc_psrl_upper_merc_m03", "maleMerc_psrl_upper_merc_m05", "maleMerc_psrl_upper_merc_m06", "maleMerc_psrl_upper_merc_m07", "maleMerc_psrl_upper_merc_m08", "maleMerc_psrl_upper_merc_m09", "maleMerc_psrl_upper_merc_m04", "maleMerc_psrl_upper_merc_m10"),
		new PoolSpec("maleMiner", "maleScav1", "maleMiner_psrl_miner_m01", "maleMiner_psrl_miner_m02", "maleMiner_psrl_miner_m03", "maleMiner_psrl_miner_m04", "maleMiner_psrl_miner_m05", "maleMiner_psrl_miner_m06", "maleMiner_psrl_miner_m07"),
		new PoolSpec("maleRev", "maleRev1", "maleRev_psrl_rev_m01", "maleRev_psrl_rev_m02", "maleRev_psrl_rev_m03", "maleRev_psrl_rev_m04", "maleRev_psrl_rev_m05"),
		new PoolSpec("maleScav", "maleScav1", "maleScav_psrl_scav_m01", "maleScav_psrl_scav_m02", "maleScav_psrl_scav_m03", "maleScav_psrl_scav_m04", "maleScav_psrl_scav_m05", "maleScav_psrl_scav_m06", "maleScav_psrl_scav_m07", "maleScav_psrl_scav_m08", "maleScav_psrl_scav_m09", "maleScav_psrl_scav_m10"),
		new PoolSpec("maleSci@lower", "maleSci1", "maleSci_psrl_sci01", "maleSci_psrl_sci04", "maleSci_psrl_lower_mid_sic_m03", "maleSci_psrl_lower_mid_sic_m04", "maleSci_psrl_lower_mid_sic_m05", "maleSci_psrl_lower_mid_sic_m06", "maleSci_psrl_lower_mid_sic_m07", "maleSci_psrl_lower_mid_sic_m08"),
		new PoolSpec("maleSci@upper", "maleSci1", "maleMed_psrl_med01", "maleMed_psrl_med03", "maleMed_psrl_med05", "maleSci_psrl_mid_med_m01", "maleSci_psrl_mid_med_m02", "maleSci_psrl_upper_sic_m05", "maleSci_psrl_upper_sic_m06", "maleSci_psrl_upper_sic_m08", "maleSci_psrl_upper_sic_m09", "maleSci_psrl_upper_sic_m07"),
		new PoolSpec("maleSec", "maleSec1", "maleSec_psrl_sec_m01", "maleSec_psrl_sec_m02", "maleSec_psrl_sec_m03", "maleSec_psrl_sec_m04", "maleSec_psrl_sec_m05"),
		new PoolSpec("maleUpper", "maleUpper1", "maleUpper_psrl_resident_upper_01", "maleUpper_psrl_resident_upper_03", "maleUpper_psrl_resident_upper_05", "maleUpper_psrl_resident_upper_07", "maleUpper_psrl_resident_upper_09", "maleUpper_psrl_resident_upper_13", "maleUpper_psrl_resident_upper_15", "maleUpper_psrl_resident_upper_16", "maleUpper_psrl_resident_upper_18", "maleUpper_psrl_resident_upper_m10", "maleUpper_psrl_resident_upper_m12", "maleUpper_psrl_resident_upper_m13", "maleUpper_psrl_resident_upper_m14", "maleUpper_psrl_resident_upper_m30"),
		new PoolSpec("retired_aquafarmer", "retired_aquafarmer", "retired_aquafarmer_psrl_r02_aqua_m01", "retired_aquafarmer_psrl_r02_aqua_m02", "retired_aquafarmer_psrl_r02_aqua_f02", "retired_aquafarmer_psrl_r02_aqua_f06", "retired_aquafarmer_psrl_r02_aqua_f08"),
		new PoolSpec("augULMale", "augULMale1", "augULMale_psrl_augUL_m01", "augULMale_psrl_augUL_m02", "augULMale_psrl_augUL_m03", "augULMale_psrl_augUL_m04", "augULMale_psrl_augUL_m05", "augULMale_psrl_augUL_m06", "augULMale_psrl_augUL_m07"),
		new PoolSpec("augULFemale", "augULFemale1", "augULFemale_psrl_augUL_f01", "augULFemale_psrl_augUL_f02", "augULFemale_psrl_augUL_f03", "augULFemale_psrl_augUL_f04", "augULFemale_psrl_augUL_f05", "augULFemale_psrl_augUL_f06", "augULFemale_psrl_augUL_f07"),
		new PoolSpec("augLLMale", "augLLMale1", "augLLMale_psrl_augLL_m01", "augLLMale_psrl_augLL_m02", "augLLMale_psrl_augLL_m03", "augLLMale_psrl_augLL_m04", "augLLMale_psrl_augLL_m05", "augLLMale_psrl_augLL_m06", "augLLMale_psrl_augLL_m07", "augLLMale_psrl_augLL_m08"),
		new PoolSpec("augLLFemale", "augLLFemale1", "augLLFemale_psrl_augLL_f01", "augLLFemale_psrl_augLL_f02", "augLLFemale_psrl_augLL_f03", "augLLFemale_psrl_augLL_f04", "augLLFemale_psrl_augLL_f05", "augLLFemale_psrl_augLL_f06", "augLLFemale_psrl_augLL_f07", "augLLFemale_psrl_augLL_f08", "augLLFemale_psrl_augLL_f09"),
		new PoolSpec("augBMMale", "augBMMale1", "augBMMale_psrl_augBM_m01", "augBMMale_psrl_augBM_m02", "augBMMale_psrl_augBM_m03", "augBMMale_psrl_augBM_m04", "augBMMale_psrl_augBM_m05", "augBMMale_psrl_augBM_m06", "augBMMale_psrl_augBM_m07"),
		new PoolSpec("augBMFemale", "augBMFemale1", "augBMFemale_psrl_augBM_f01", "augBMFemale_psrl_augBM_f02", "augBMFemale_psrl_augBM_f03", "augBMFemale_psrl_augBM_f04", "augBMFemale_psrl_augBM_f05", "augBMFemale_psrl_augBM_f06", "augBMFemale_psrl_augBM_f07"),
		new PoolSpec("maleChemist", "maleSci1", "maleChemist_psrl_lower_chemist_m01", "maleChemist_psrl_lower_chemist_m02", "maleChemist_psrl_lower_chemist_m03", "maleChemist_psrl_lower_chemist_m05", "maleChemist_psrl_lower_chemist_m06", "maleChemist_psrl_lower_chemist_m07"),
		new PoolSpec("femaleChemist", "femaleSci1", "femaleChemist_psrl_lower_chemist_f01", "femaleChemist_psrl_lower_chemist_f02", "femaleChemist_psrl_lower_chemist_f04", "femaleChemist_psrl_lower_chemist_f05", "femaleChemist_psrl_lower_chemist_f06", "femaleChemist_psrl_lower_chemist_f07"),
		new PoolSpec("retired_chemist", "retired_chemist", "retired_chemist_psrl_m01", "retired_chemist_psrl_m02", "retired_chemist_psrl_m03", "retired_chemist_psrl_m04", "retired_chemist_psrl_f01", "retired_chemist_psrl_f02", "retired_chemist_psrl_f03"),
		new PoolSpec("lowerInventor", "femaleSci1", "lowerInventor_psrl_inventor_m01", "lowerInventor_psrl_inventor_m02", "lowerInventor_psrl_inventor_m03", "lowerInventor_psrl_inventor_m04", "lowerInventor_psrl_inventor_m05", "lowerInventor_psrl_inventor_f01", "lowerInventor_psrl_inventor_f02", "lowerInventor_psrl_inventor_f03", "lowerInventor_psrl_inventor_f04", "lowerInventor_psrl_inventor_f05")
	};

	internal static readonly Dictionary<string, string> LegacyFallbacks = new Dictionary<string, string>
	{
		{ "femaleChef_psrl_chef06", "femaleChef1" },
		{ "femaleChef_psrl_chef07", "femaleChef1" },
		{ "femaleChef_psrl_chef09", "femaleChef1" },
		{ "femaleSci_psrl_mid_sci_f01", "femaleSci1" },
		{ "femaleSci_psrl_mid_sci_f02", "femaleSci1" },
		{ "femaleSci_psrl_sci07", "femaleSci1" },
		{ "femaleSci_psrl_sci08", "femaleSci1" },
		{ "femaleSci_psrl_sci10", "femaleSci1" },
		{ "femaleSci_psrl_sci11", "femaleSci1" },
		{ "femaleUpper_psrl_resident_upper_06", "femaleUpper1" },
		{ "femaleUpper_psrl_resident_upper_22", "femaleUpper1" },
		{ "maleMed_psrl_med02", "maleMed1" },
		{ "maleMed_psrl_med04", "maleMed1" },
		{ "maleSci_psrl_mid_sci_m01", "maleSci1" },
		{ "maleSci_psrl_mid_sci_m02", "maleSci1" },
		{ "maleSci_psrl_mid_sci_m03", "maleSci1" },
		{ "maleSci_psrl_sci02", "maleSci1" },
		{ "maleSci_psrl_sci03", "maleSci1" },
		{ "maleSci_psrl_sci05", "maleSci1" }
	};

	internal static IEnumerable<MethodBase> OrdinaryFactories()
	{
		yield return ModReflect.Target(typeof(StoreClientList), "CreateSpacerClientFood", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateUpperLowerVisitor", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateUpperLowerVisitorLuxury", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreatePoisonBuyer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateSpacerClientFoodVariety", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateSpacerClientAmenityVariety", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateJunker", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateJunkerSellOnly", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateFarmerClientStandard", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateStampSeller", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateScrapper", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateScavGeneral", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateScavCrate", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateInsScav", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateThief", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreatePettyThief", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateFoodThief", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateInspectionClient", new Type[2]
		{
			typeof(int),
			typeof(bool)
		});
		yield return ModReflect.Target(typeof(StoreClientList), "CreateMercBuyer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateGunsmith", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateLowerLevelRareMerchant", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateSecSurplusMerchant", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateSecRequisitionOfficer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateCluelessTouristBuyer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateBrokeUpperLevel", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateTouristWeaponSouvenirBuyer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateTouristJunkSouvenirBuyer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateFoodBankBuyer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateCriminalBuyerThief", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateCriminelMerc", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateUpperLevelCharity", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateFlexiBuyer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateWaterScavenger", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateThirstySpacer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateHydrationSeeker", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateWaterShopper", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateWaterStockPiler", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateScavFood", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateHungrySpacer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateSpacerChef", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateExpeditionSupplier", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateInjuredSpacer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateLowLevelDoctor", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateLowerRepairman", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateScrapper", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateMaintenanceWorker", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateStationEngineer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateSpacerHousehold", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateYoungSpacer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateFamilyMother", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateCitizen", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateUpperMaid", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreateNurse2", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreateStationEngineer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreateScavWater", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreateScavHaul", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreatePatrolOfficer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreateWounded", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreateUpperLevelVisitor", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreateMinorMerc", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreateAnnoyedEngineer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreateSickLowers", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreateFarmerMinor", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreateConspiracyClient", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListRev), "CreateRevolutionaryBuyer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListRev), "CreateRevQuartermaster", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListSecurity), "CreateSecurityOfficer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListEvent), "CreatePanicBuyerClient", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListEvent), "CreateClinicVolunteerClient", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListEvent), "CreatePharmacistClient", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListEvent), "CreateFarmerSeedClient", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListGun), "CreateLLGunBuyer", new Type[1] { typeof(GunOrderData) });
		yield return ModReflect.Target(typeof(StoreClientListGun), "CreateMercGunBuyer", new Type[1] { typeof(GunOrderData) });
		yield return ModReflect.Target(typeof(StoreClientListGun), "CreateULBuyer", new Type[1] { typeof(GunOrderData) });
		yield return ModReflect.Target(typeof(StoreClientListGun), "CreateLLGunSeller", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListGun), "CreateMercGunSeller", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTierSubstance), "CreateDesperateAddict", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTierSubstance), "CreateWornOutSpacer", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTierSubstance), "CreateUpperLevelHedonist", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTierWeapon), "CreateScavenger", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTierWeapon), "CreateSelfDefenseEnthusiast", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListSpec), "CreateRetiredRancher", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListSpec), "CreateRetiredWinemaker", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListSpec), "CreateRetiredGunsmith", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListSpec), "CreateRetiredWaterMerchant", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListSpec), "CreateRetiredJunker", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListSpec), "CreateRetiredJunkerIntro", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreateNurse1", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateClinicNurse", new Type[0]);
	}
}
