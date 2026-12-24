// Boss and zone names. From BossNotifier by Mattexe (MIT, see LICENSE.txt).
// Entries marked "5.0" were added for this port.
using System.Collections.Generic;
using EFT;

namespace BossNotifier;

internal static class Names
{
    public static readonly Dictionary<WildSpawnType, string> Bosses = new Dictionary<WildSpawnType, string>() {
        { WildSpawnType.bossBully, "Reshala" },
        { WildSpawnType.bossKnight, "Knight" },
        { WildSpawnType.followerBigPipe, "Big Pipe" },
        { WildSpawnType.followerBirdEye, "Birdeye" },
        { WildSpawnType.sectantPriest, "Cultists" },
        { WildSpawnType.bossTagilla, "Tagilla" },
        { WildSpawnType.bossKilla, "Killa" },
        { WildSpawnType.bossZryachiy, "Zryachiy" },
        { WildSpawnType.bossGluhar, "Glukhar" },
        { WildSpawnType.bossSanitar, "Sanitar" },
        { WildSpawnType.bossKojaniy, "Shturman" },
        { WildSpawnType.bossBoar, "Kaban" },
        { WildSpawnType.gifter, "Santa Claus" },
        { WildSpawnType.arenaFighterEvent, "Blood Hounds" },
        { WildSpawnType.crazyAssaultEvent, "Crazy Scavs" },
        { WildSpawnType.exUsec, "Rogues" },
        { WildSpawnType.bossKolontay, "Kollontay" },
        { WildSpawnType.bossPartisan, "Partisan" },
        // 5.0
        { WildSpawnType.exUsecFree, "Rogues" },
        { WildSpawnType.bossTagillaAgro, "Shadow of Tagilla" },
        { WildSpawnType.bossKillaAgro, "Vengeful Killa" },
        { WildSpawnType.infectedTagilla, "Infected Tagilla" },
        { WildSpawnType.bossWedge, "Wedge" },
        { WildSpawnType.bossWedgeLab, "Wedge" },
    };

    public static readonly Dictionary<string, string> Zones = new Dictionary<string, string>() {
        // === CUSTOMS ===
        {"ZoneBrige", "Bridge" },
        {"ZoneCrossRoad", "Crossroads" },
        {"ZoneDormitory", "Dormitory" },
        {"ZoneGasStation", "Gas Station" },
        {"ZoneFactoryCenter", "Factory Center" },
        {"ZoneFactorySide", "Factory Side" },
        {"ZoneOldAZS", "Old Gas Station" },
        {"ZoneBlockPost", "Checkpoint" },
        {"ZoneTankSquare", "Old Construction" },
        {"ZoneWade", "RUAF Roadblock" },
        {"ZoneCustoms", "Customs" },
        {"ZoneScavBase", "Scav Base" },

        // === FACTORY ===
        {"BotZone", "" },

        // === INTERCHANGE ===
        {"ZoneCenterBot", "Center Floor 2" },
        {"ZoneCenter", "Center Floor 1" },
        {"ZoneOLI", "OLI" },
        {"ZoneIDEA", "IDEA" },
        {"ZoneGoshan", "Goshan" },
        {"ZoneIDEAPark", "IDEA Parking" },
        {"ZoneOLIPark", "OLI Parking" },
        {"ZoneTrucks", "Trucks" },
        {"ZoneRoad", "Road" },
        {"ZonePowerStation", "Power Station" },

        // === LABS ===
        {"BotZoneFloor1", "Floor 1" },
        {"BotZoneFloor2", "Floor 2" },
        {"BotZoneBasement", "Basement" },
        {"BotZoneGate1", "Gate 1" },
        {"BotZoneGate2", "Gate 2" },

        // === LIGHTHOUSE ===
        {"Zone_Containers", "Containers" },
        {"Zone_Rocks", "Rocks" },
        {"Zone_Chalet", "Chalet" },
        {"Zone_Village", "Village" },
        {"Zone_Bridge", "Bridge" },
        {"Zone_OldHouse", "Old House" },
        {"Zone_LongRoad", "Long Road" },
        {"Zone_RoofBeach", "Roof Beach" },
        {"Zone_DestroyedHouse", "Destroyed House" },
        {"Zone_RoofContainers", "Roof Containers" },
        {"Zone_Blockpost", "Checkpoint" },
        {"Zone_RoofRocks", "Roof Rocks" },
        {"Zone_TreatmentRocks", "Treatment Rocks" },
        {"Zone_TreatmentContainers", "Treatment Containers" },
        {"Zone_TreatmentBeach", "Treatment Beach" },
        {"Zone_Hellicopter", "Helicopter" },
        {"Zone_SniperPeak", "Sniper Peak" },
        {"Zone_Island", "Island" },

        // === RESERVE ===
        {"ZoneRailStrorage", "Rail Storage" },
        {"ZonePTOR1", "Black Pawn" },
        {"ZonePTOR2", "White Knight" },
        {"ZoneBarrack", "Barracks" },
        {"ZoneBunkerStorage", "Bunker Storage" },
        {"ZoneSubStorage", "Sub Storage" },
        {"ZoneSubCommand", "Sub Command" },

        // === GROUND ZERO ===
        {"ZoneSandbox", "" },

        // === SHORELINE ===
        {"ZoneGreenHouses", "Green Houses" },
        {"ZoneIsland", "Island" },
        {"ZoneForestGasStation", "Forest Gas Station" },
        {"ZoneBunker", "Bunker" },
        {"ZoneBusStation", "Bus Station" },
        {"ZonePort", "Pier" },
        {"ZoneForestTruck", "Forest Truck" },
        {"ZoneForestSpawn", "Forest" },
        {"ZoneSanatorium1", "Sanatorium West" },
        {"ZoneSanatorium2", "Sanatorium East" },
        {"ZoneStartVillage", "Village" },
        {"ZoneMeteoStation", "Weather Station" },
        {"ZoneRailWays", "Railways" },
        {"ZoneSmuglers", "Smugglers" },
        {"ZonePassClose", "Pass" },
        {"ZoneTunnel", "Tunnel" },

        // === STREETS ===
        {"ZoneSW01", "SW01" },
        {"ZoneConstruction", "Construction" },
        {"ZoneCarShowroom", "Car Showroom" },
        {"ZoneCinema", "Cinema" },
        {"ZoneFactory", "Factory" },
        {"ZoneHotel_1", "Hotel 1" },
        {"ZoneHotel_2", "Hotel 2" },
        {"ZoneConcordia_1", "Concordia" },
        {"ZoneConcordiaParking", "Concordia Parking" },
        {"ZoneColumn", "Column" },
        {"ZoneSW00", "SW00" },
        {"ZoneStilo", "Stilo" },
        {"ZoneCard1", "Cardinal" },
        {"ZoneMvd", "MVD" },
        {"ZoneClimova", "Klimova" },

        // === WOODS ===
        {"ZoneWoodCutter", "Wood Cutter" },
        {"ZoneHouse", "House" },
        {"ZoneBigRocks", "Big Rocks" },
        {"ZoneHighRocks", "High Rocks" },
        {"ZoneMiniHouse", "Mini House" },
        {"ZoneRedHouse", "Red House" },
        {"ZoneScavBase2", "Scav Base" },
        {"ZoneClearVill", "Village" },
        {"ZoneBrokenVill", "Broken Village" },
        {"ZoneUsecBase", "USEC Base" },
        {"ZoneStoneBunker", "Stone Bunker" },
        {"ZoneDepo", "Depot" },
        // 5.0
        {"ZoneTagilla", "" },
    };
}
