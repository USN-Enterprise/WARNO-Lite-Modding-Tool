using WarnoLiteModdingTool.App.Localisation;

namespace WarnoLiteModdingTool.App.Controls;

// Labels and navigation hints only. Definitions and editable targets come from the open mod.
internal static class CapabilityNames
{
    internal static readonly Dictionary<string, (string Chinese, string English, string Path)> Specialties = new()
    {
        ["_era"] = ("爆炸反应装甲 ERA", "Explosive reactive armor (ERA)", "TDamageModuleDescriptor.BlindageProperties.ExplosiveReactiveArmor"),
        ["_mountaineer"] = ("山地步兵", "Mountaineer", "TLandMovementModuleDescriptor.TerrainSpeedFactors"),
        ["_amphibie"] = ("两栖", "Amphibious", "PathfindType + UnitMovingType"),
        ["_para"] = ("伞兵前置部署", "Airborne deployment", "TDeploymentShiftModuleDescriptor.DeploymentShiftGRU"),
        ["_sf"] = ("特种部队", "Special forces", "ExperienceLevelsPackDescriptor · noSIGINT"),
        ["_gunship_plane"] = ("炮艇机", "Gunship", "Capacite_gunship_plane + Gunship"),
        ["_leader"] = ("指挥", "Commander", "TCommanderModuleDescriptor + TInfluenceMapModuleDescriptor + InfmapCommander"),
        ["_transport1"] = ("运输 1", "Transport 1", "TTransporterModuleDescriptor.TransportableTagSet"),
        ["_transport2"] = ("运输 2", "Transport 2", "TTransporterModuleDescriptor.TransportableTagSet"),
        ["_airlift"] = ("空运载具", "Airlift carrier", "TransportableTagSet · CanBeAirlifted"),
        ["_canBeAirlifted"] = ("可被空运", "Airliftable", "TagSet · CanBeAirlifted + TTransportableModuleDescriptor"),
        ["_smoke_launcher"] = ("车载烟幕发射器", "Smoke launcher", "TMountedWeaponDescriptor.Ammunition → SmokeDescriptor · ShootDefensiveSmoke"),
        ["_dive_bomber"] = ("俯冲轰炸", "Dive bomber", "AttackStrategiesDescriptorsSortedByPriority · DiveBombAttackStrategyDescriptor"),
        ["_level_bomber"] = ("水平轰炸", "Level bomber", "AttackStrategiesDescriptorsSortedByPriority · BombAttackStrategyDescriptor"),
        ["_falseflag"] = ("假旗", "False flag", "noSIGINT · MimeticName"),
        ["_fireDirection"] = ("火力指挥", "Fire direction", "Capacite_fireDirection"),
        ["_reco"] = ("侦察", "Reconnaissance", "Reco · VisionRangesGRU · OpticalStrengths")
    };

    internal static readonly Dictionary<string, (string Chinese, string English)> Internal = new()
    {
        ["UAV"] = ("无人机", "UAV"),
        ["Artillerie_tag_on_shoot"] = ("火炮射后暴露", "Artillery firing signature"),
        ["StressOnMiss_low"] = ("导弹压制 · 低", "Missile stress · low"),
        ["StressOnMiss_mid"] = ("导弹压制 · 中", "Missile stress · medium"),
        ["StressOnMiss_high"] = ("导弹压制 · 高", "Missile stress · high"),
        ["gunship_plane"] = ("炮艇机抗压制", "Gunship suppression resistance"),
        ["SF_feedback"] = ("特种部队图标反馈", "Special forces feedback"),
        ["security_feedback"] = ("警戒反馈", "Security feedback"),
        ["poorly_trained"] = ("训练不足", "Poorly trained"),
        ["fireDirection"] = ("火力指挥", "Fire direction"),
        ["Trepied_no_Trepied"] = ("三脚架准备", "Tripod setup"),
        ["Trepied"] = ("三脚架", "Tripod"),
        ["Bouclier_Anti_Suppression_50"] = ("抗压制 50", "Suppression resistance 50"),
        ["Bouclier_Anti_Suppression_99"] = ("抗压制 99", "Suppression resistance 99"),
        ["Cowering_Rampe_Capacite"] = ("压制爬行", "Cowering crawl"),
        ["Cowering_Stop_Capacite"] = ("压制停止", "Cowering stop"),
        ["Debarque_camion"] = ("卡车卸载惩罚", "Truck dismount penalty"),
        ["Declare_hors_transport"] = ("离开运输状态", "Outside transport"),
        ["Infanterie_Dissimulee"] = ("步兵隐蔽", "Concealed infantry"),
        ["Infanterie_Retranchee"] = ("步兵固守", "Entrenched infantry"),
        ["Malus_Suppress_AllTime"] = ("压制惩罚", "Suppression penalty"),
        ["Malus_Suppress_Zone_Influence_Ennemie"] = ("敌区压制惩罚", "Enemy zone suppression penalty"),
        ["Tank_Dissimule"] = ("坦克隐蔽", "Concealed tank")
    };

    internal static string Local(string cn, string en) => UiText.Current.English ? en : cn;
}
