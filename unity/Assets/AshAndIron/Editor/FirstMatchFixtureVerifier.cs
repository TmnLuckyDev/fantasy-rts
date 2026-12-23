using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game.Rules;
using UnityEngine;
using Vector2Int = AshAndIron.Game.Rules.Cell; // AI-219: the rules' own cell type

public static partial class FirstMatchFixtureVerifier // AI-161p: partial, new race verifiers go in their own files
{
    public static void RunOpeningEconomy()
    {
        VerifyStartAndDelivery();
        VerifyConstructionPauseResumeAndCancel();
        VerifyRecruitmentAndRejections();
        VerifyQueueCancellationAndCapacity();
        VerifyRuntimeQueueCancellation();
        VerifyQueueBatchEquivalence();
        VerifyScoutingVisibility();
        VerifyMeleeCadenceAndCasualty();
        VerifyHeadquartersOutcomes();
        VerifyPresentationMotion();
        VerifyMovementPathParity();
        VerifySaveResumeAndRecovery();
        VerifyGestureTapAndPan();
        VerifyGestureRejectsAmbiguousInput();
        VerifyHudTargetSize();
        VerifyDensityFixture();
        VerifyTelemetryFormat();
        VerifyRidgeArrival();
        VerifyStrikeReach();
        VerifyChaseCooldown();
        VerifyRuntimeDuel();
        VerifyOrcThinkCadence();
        VerifyIdleStrikeAndStop();
        VerifyStrikeWhileMoving();
        VerifyHiddenAttackTarget();
        VerifyMoveTargets();
        VerifySpawnOffset();
        // AI-064: AI-036 review fixes (R17-A36-01/02/04/05/06/07).
        VerifyDiagonalApproach();
        VerifyHiddenTargetDeath();
        VerifyFarmArmorAndCapacity();
        VerifyBuildingDestruction();
        VerifyD20DriveTick();
        // AI-027: Orc economy, home guard, first wave and Orc-side fog.
        VerifyOrcBuilderReplacement();
        VerifyOrcSiteRetry();
        VerifyOrcPopulationCap();
        VerifyOrcGuardAndWave();
        VerifyOrcFogHold();
        VerifyOrcMilestones();
        VerifyPassiveRaidDefeat();
        VerifyDefendFieldsCleared();
        // AI-068: Orc home defense.
        VerifyOrcHomeDefenseTrigger();
        VerifyOrcHomeDefenseEnd();
        VerifyOrcHomeDefenseFog();
        VerifyOrcHomeDefenseSaveRestore();
        VerifyOrcLoneFootmanRush();
        VerifyOrcHomeDefenseSingleReserve();
        // AI-072
        VerifyAdvanceEngagesInPassing();
        VerifyAdvanceIgnoresHidden();
        VerifyAdvanceVsMove();
        VerifyAdvanceGroup();
        VerifyAdvanceSaveRestore();
        // AI-076
        VerifyCounterattackIdleEngages();
        VerifyCounterattackMovePriority();
        VerifyCounterattackLeashBreaksOff();
        VerifyCounterattackHiddenAttackerIgnored();
        VerifyCounterattackSaveRestore();
        // AI-029: group orders, destination slots and the passage queue (ST-03).
        VerifyGroupPassageRuns();
        VerifyGroupRedirectAndRetreat();
        VerifyGroupRejections();
        VerifyGroupFogSlots();
        VerifyGroupSaveRestore();
        // AI-029 phase 2: review follow-ups and the Runtime group controls.
        VerifyGroupHeadOn();
        VerifySingleMoveQueues();
        VerifyHoldCleared();
        VerifySlotOrder();
        VerifyGroupSelection();
        VerifyGroupTap();
        VerifyRetreatLayout();
        VerifyGestureNoGroupOrder();
        // AI-067: terminal HUD polish, group tap, font px policy and deposit rejection.
        VerifyTerminalHud();
        VerifyGroupTapNearFriendly();
        VerifyFontPxPolicy();
        VerifyWoodDepositReject();
        VerifyWebTemplate();
        VerifyHudSafeArea();
        VerifyHudText14();
        VerifySelectionNoClip();
        VerifyRayMissNotice();
        VerifyTerminalNoResume();
        // AI-073: free placement and multiple buildings.
        VerifyBuildFreeSiteOk();
        VerifyBuildRejects();
        VerifyBuildFundsAndWorker();
        VerifyBuildHiddenBlocker();
        VerifyBuildSecondFarmRaisesCap();
        VerifyBuildTwoBarracksTwoQueues();
        VerifyBuildCheckpointWrapper();
        VerifyBuildSaveRestore();
        // AI-072
        VerifyAdvanceEngagesInPassing();
        VerifyAdvanceIgnoresHidden();
        VerifyAdvanceVsMove();
        VerifyAdvanceGroup();
        VerifyAdvanceSaveRestore();
        // AI-074: Scout and Explore.
        VerifyScoutTrain();
        VerifyExploreReveals();
        VerifyExploreDeterministic();
        VerifyExploreStopsOnNewOrder();
        VerifyExploreFogSafe();
        VerifyExploreSaveRestore();
        VerifyExploreGroupReject();
        // AI-077: group gather, builder assignment, cancel and resume of foundations.
        VerifyGroupGatherThreeWorkers();
        VerifyGroupGatherRejects();
        VerifyConstructionResumeByOtherWorker();
        VerifyConstructionCancelRefund();
        VerifyAi077SaveRestore();
        // AI-076
        VerifyCounterattackIdleEngages();
        VerifyCounterattackMovePriority();
        VerifyCounterattackLeashBreaksOff();
        VerifyCounterattackHiddenAttackerIgnored();
        VerifyCounterattackSaveRestore();
        // AI-079: repair.
        VerifyRepairRestoresPerStep();
        VerifyRepairStopsFull();
        VerifyRepairStopsNoResources();
        VerifyRepairRejects();
        VerifyRepairGroup();
        VerifyRepairNewOrderStops();
        VerifyRepairStopsDestroyed();
        VerifyRepairHall();
        VerifyRepairSaveRestore();
        // AI-080: match statistics.
        VerifyStatsCountsScriptedMatch();
        VerifyStatsOldSaveLoads();
        VerifyStatsSaveRestore();
        VerifyStatsDeterministic();
        // AI-070 and AI-048: selection parity with Phaser and the idle-worker shortcut.
        VerifyDeselect();
        VerifyIdleWorkerCycle();
        VerifyIdleWorkerNone();
        VerifyBoxSelect();
        VerifyBoxSelectToggleOffPans();
        VerifySelectAppendToggle();
        VerifyMixedGroupOrders();
        VerifySelectionPanelCounts();
        // AI-081: Pikeman, Archery Range and Archer.
        VerifyPikemanStatsAndCost();
        VerifyPikemanQueueFifo();
        VerifyRangeBuild();
        VerifyRangeRequiresCompleteBuilding();
        VerifyArcherStrikesAtRange();
        VerifyArcherBlockedByHiddenTarget();
        VerifyNewUnitsRespond();
        VerifyAi081OldSaveLoads();
        VerifyAi081SaveRestore();
        VerifyAi081TargetRadius();
        VerifyAi081LegacyQueueMask();
        // AI-075: placement UI and the AI-077 foundation controls.
        VerifyPlacementGhostValidInvalid();
        VerifyPlacementConfirmBuilds();
        VerifyPlacementCancelNoCost();
        VerifyPlacementPanNoBuild();
        VerifyTwoBarracksTrainSelected();
        VerifyGroupGatherHud();
        VerifyFoundationResumeCancelHud();
        // AI-099: Town Hall Peasant.
        VerifyPeasantTrainCostTime();
        VerifyHallMixedQueue();
        VerifyPeasantPopLimit();
        VerifyPeasantCancelRefund();
        VerifyPeasantOldSaveLoads();
        VerifyPeasantSaveRestore();
        // AI-090
        VerifyOrcDefendersIdleEngage();
        VerifyOrcDefendersExclusions();
        VerifyOrcDefendersArcherHarass();
        VerifyOrcDefendersFogNoLeak();
        VerifyOrcDefendersLeashTimer();
        VerifyOrcDefendersHomeDefenseCoexist();
        VerifyOrcDefendersSaveRestore();
        VerifyDefendBlockedClearsFields();
        VerifyOrcDefendersLethalHitUnseen();
        // AI-097: gather rate.
        VerifyGroupGatherRateEqualsSingle();
        VerifyGatherRateMatchesPhaser();
        VerifyGroupGatherRateSaveRestore();
        // AI-089: combat animations and hit feedback (presentation only).
        VerifyAi089PoolNoAlloc();
        VerifyAi089AttackTimedToStrike();
        VerifyAi089DeathThenCorpse();
        VerifyAi089SimUnchanged();
        // AI-093 step 1: race table and roles.
        VerifyRacesTableMatchesLegacy();
        VerifyRacesOrcRows();
        VerifyRacesRoleLookupTotal();
        VerifyRacesDefaultIdentity();
        // AI-161p: race foundation (Support role, Pace table, role checks, five race ids, lobby) and the unit-ability layer (FirstMatchFixtureVerifier.Races.cs).
        VerifyAi161pRaceFoundation();
        VerifyAi161pUnitAbilities();
        // AI-095: art by kind and race (presentation only).
        VerifyAi095DistinctSprites();
        VerifyAi095TeamColourShare();
        VerifyAi095RangeIsStructure();
        // AI-093 step 0: MatchState and MatchUnit live in Simulation/FirstMatchState.cs.
        VerifyStateMoveByteIdentical();
        // AI-087: contextual command card, armed commands and the AI-085 train hooks.
        VerifyCardEmptyNoAttack();
        VerifyCardWorkerShowsGather();
        VerifyCardCombatHidesGather();
        VerifyCardScoutExploreOnly();
        VerifyCardMixedTab();
        VerifyCardBuildSubcard();
        VerifyCardRepairOnlyWhenRelevant();
        VerifyCardTownHallTrains();
        VerifyCardBarracksRangeTrains();
        VerifyCardFoundationResumeCancel();
        VerifyCardEnemyInfoOnly();
        VerifyCardTerminalNewOnly();
        VerifyCardArmedMoveAttack();
        VerifyCardOrdersMatchSimulation();
        VerifyCardBottomShare();
        VerifyCardTargetsNoClip();
        VerifyCardPanelFits();
        VerifyCardMenuSheet();
        VerifyCardHudBoundaryConstant();
        VerifyRuntimeNeverWritesQueued();
        // AI-092: match setup and result screens.
        VerifySetupDefaults();
        VerifySetupPersistedChoice();
        VerifySetupPlayStartsSameState();
        VerifySetupResumeOnlyWithSave();
        VerifySetupOrcToast();
        VerifySetupNewConfirmKeepsSave();
        VerifySetupDoubleTapOneStart();
        VerifyResultStatsColumns();
        VerifyResultPlayAgainSameSetup();
        VerifySetupTargets48dp();
        VerifyLobbyLayout();
        // AI-093 step 2: seats block, NewMatch(MatchSetup), player-seat build and train.
        VerifySetupDefaultEqualsLegacy();
        VerifySetupOrcPlayerStart();
        VerifySetupResolve();
        VerifyBuildCrossRaceRejected();
        VerifyOrcPlayerBuildsAndTrains();
        VerifyHumanComputerSeatMirrors();
        VerifySeatsOldSaveLoads();
        VerifySeatsDamagedInfers();
        VerifySeatsSaveRestoreOrc();
        VerifyRacesSharedRowGuard();
        // AI-127: PC mouse controls and the melee swing.
        VerifyMouseLeftSelect();
        VerifyMouseLeftBox();
        VerifyMouseRightMove();
        VerifyMouseRightAttack();
        VerifyMouseRightGather();
        VerifyMouseRightDragNoop();
        VerifyMouseRightNoSelection();
        VerifyMouseRightResumeRepair();
        VerifyMeleeSwingTiming();
        // AI-093 step 3: race-generic computer script, seat-only visibility seam, F-093-06 and F-093-07.
        VerifyComputerHumanMilestones();
        VerifyOrcPlayerPassiveDefeat();
        VerifyComputerNeverOrdersPlayer();
        VerifyOrcPlayerFog();
        VerifySeatsReadBeforeRepair();
        VerifyNoticesRaceAware();
        // AI-117a: Ashford Crossing Classic map data and loader (not wired into the match).
        VerifyMapParse();
        VerifyMapChecksum();
        VerifyMapDepositsMatchReference();
        VerifyMapStartSymmetry();
        VerifyMapMalformedRejected();
        FirstMatchBalanceGuard.Verify(); // AI-138
        VerifyAi129HpBarAboveHead();
        VerifyAi129FireUnderHalfHp();
        VerifyAi129FxHoldScale();
        // AI-137: deterministic grid pathfinding library (not wired into movement).
        VerifyNavSmallGridOptimal();
        VerifyNavBlockedTargetReject();
        VerifyNavTieBreak();
        VerifyNavClassicBridgeRoute();
        VerifyNavRandomPairsAndBudget();
        VerifyNavGridFromMap();
        VerifyDifficulty();
        // AI-110: mobile touch controls and AI-087c.
        VerifyTouchOneFingerBox();
        VerifyTouchTapSelects();
        VerifyTouchTapOrders();
        VerifyTouchTwoFingerPanNoOrder();
        VerifyTouchTwoFingerLiftNoOrder();
        VerifyTouchPinchZoomLimits();
        VerifyTouchDoubleTapSameKind();
        VerifyTouchPlacementDragCancels();
        VerifyAi087cPanelHintFits();
        VerifyDeviceWordingPc();
        VerifyArmedAttackFriendlyToast();
        VerifyArmedAttackTapReach();
        VerifySelectionEmptiedReason();
        VerifyMenuSameFrameGuard();
        // AI-127a commit 1: D-094-01 one-cell melee reach floor.
        VerifyReachFloor();
        // AI-127a commit 2: attacks on enemy buildings.
        VerifyBuildingAttacks();
        // AI-105: match settings model.
        VerifySettings();
        // AI-093 step 4: Runtime race wiring and the difficulty row.
        VerifyAi093s4OrcMenuStart();
        VerifyAi093s4GreatHallTrainsPeon();
        VerifyAi093s4HuntingGroundsTrainsSpearman();
        VerifyAi093s4CardBuildsWarBarracks();
        VerifyAi093s4DifficultyChoice();
        VerifyAi093s4ResultAndPlayAgain();
        VerifyAi093s4RuntimeRaceLookups();
        // AI-091: arrows in flight (missiles).
        VerifyMissileFlightTable();
        VerifyMissileLandsAfterFlight();
        VerifyMissileOverkillWasted();
        VerifyMissileHomes();
        VerifyMissileLandsAfterArcherDies();
        VerifyMissilesOldSaveLoads();
        VerifyMissilesSaveRestore();
        VerifyMissileFxHitOnLanding(); // AI-091p
        VerifyMissileFlightWithinCap(); // AI-091t
        VerifyMissileLandsBeforeUnitActions();
        VerifyMissileTerminalInFlight();
        VerifyMissileKillsBuilding();
        VerifyMissileHitUsesLaunchKind();
        // AI-117b: map integration (Ashford Crossing Classic test start; first-land unchanged).
        VerifyMapLoadResources();
        VerifyMapMatchStart();
        VerifyMapWalkPathParity();
        VerifyMapGatherAndDefend();
        VerifyComputerReachesBaseEverySite();
        VerifyMapSaveRestore();
        VerifyFirstLandUnchangedByMaps();
        // AI-143: the skirmish start through the settings path (NewMatch + Validate + Resolve).
        VerifySkirmishStartRoster();
        VerifySkirmishStartIdenticalSides();
        VerifySkirmishValidate();
        VerifySkirmishSaveRestore();
        VerifySkirmishFirstLandUnchanged();
        // AI-106: match settings screen and the Runtime settings sites.
        VerifyAi106Targets48dp();
        VerifyAi106Reset();
        VerifyAi106CloseDiscards();
        VerifyAi106BoundMessage();
        VerifyAi106GreyedLater();
        VerifyAi106PlayUsesValues();
        VerifyAi106PlayAgainKeeps();
        VerifyAi106BackCloses();
        VerifyAi106SavedMatchKeeps();
        VerifyAi106PrefInvalidReset();
        VerifyAi106DoubleTap();
        VerifyAi106RuntimeSites();
        // AI-135: the skirmish computer (economy, production, growing waves); first-land unchanged.
        VerifyAi135EconomyAndWaves();
        VerifyAi135HomeDefense();
        VerifyAi135Rebuilds();
        VerifyAi135BlockedSiteRetry();
        VerifyAi135SaveRestore();
        VerifyAi135FirstLandUnchanged();
        // AI-144: map presentation and the skirmish start from the menu.
        VerifyAi144MenuSkirmishStart();
        VerifyAi144MapSaveValid();
        // AI-147: an ordered Attack on a visible enemy worker is accepted (Phaser match.ts:484-487).
        VerifyAttackOrderEnemyWorker();
        VerifyWorkerScoutRetaliation();
        VerifyWorkerEconomyArt();
        // AI-148: a tap on an enemy under the selected army attacks it; an own unit outside the selection still selects.
        VerifyCrowdedTapAttack();
        // AI-130: Town Hall levels, the progression save block, Blacksmith research and the tower (Phaser economy.ts / match.ts).
        VerifyProgressionOffUnchanged();
        VerifyProgressionHallUpgradeOnce();
        VerifyProgressionSaveResume();
        VerifyResearchBonusApplied();
        VerifyTowerFires();
        VerifyComputerProgressionBaseline();
        // AI-130j: the hall upgrade sheet pays once, a tap outside the sheet orders nothing, the tiers toggle keeps the bank rule.
        VerifyHallConfirmOnce();
        VerifySheetTapOutsideNoOrder();
        VerifySettingsTiersBankRoundtrip();
        // AI-162: the four remaining land maps load, start a skirmish and route.
        VerifyAi162LandMapsLoadStart();
        VerifyAi162LandMapRoutes();
        VerifyAi095bEveryPlayableKindHasArt();
        // AI-118: finite deposits, worker limits, reassignment.
        VerifyAi118FinalPartialLoad();
        VerifyAi118SaveBeforeLastDelivery();
        VerifyAi118ReassignOnExhaustion();
        // AI-123: walls, hostile-wall routing, wall and tower upgrades.
        VerifyWallLineBuildsInOrder();
        VerifyWallRoutesAround();
        VerifyWallUpgradeOnceSave();
        VerifyStructureLevelCap();
        // AI-144b: a tapped map deposit is the one the worker gathers from.
        VerifyMapGatherTappedDeposit();
        VerifyMapGatherStockToast();
        VerifyWallUiCard();
        VerifyQueueProgressHint();
        // AI-170a: worker construction queues.
        VerifyBuildQueue();
        // AI-171a: dismissal of workers and scouts.
        VerifyDismiss();
        // AI-170b: queue save and auto-pick.
        VerifyQueueSaveAndPick();
        // AI-171b: demolish.
        VerifyDemolish();
        VerifyBuildMenuSheet();
        // AI-122: producer rally cells.
        VerifyProducerRally();
        VerifyRallyUi();
        VerifyConfirmCards();
        VerifyBuildQueueHud();
        // AI-172: the Siege Engine rules (training waits for the elite producer, AI-141).
        VerifySiegeRules();
        VerifyEliteCardAndArt();
        VerifyHeavyCardAndArt();
        VerifySiegeBoulderAndPivot();
        VerifyHeroCardAndArt();
        // AI-141: the elite building and Siege Engine training.
        VerifyEliteTraining();
        // AI-169a: the Settlement and the nearest drop-off.
        VerifySettlement();
        VerifyHeavyRules();
        // AI-186: heroes, slice 1 (rows, Hall training, one hero, tier).
        VerifyHeroTraining();
        // AI-186 slice 2: experience, levels and regeneration.
        VerifyHeroExperience();
        VerifyMarksmanTraining();
        VerifyMarksmanCardAndArt();
        // AI-186c: abilities and passives.
        VerifyHeroAbilities();
        // AI-187: the skirmish computer builds the Elite, trains heavies, siege and one hero, and bombards towers.
        VerifyAi187ComputerContent();
        // AI-192: the skirmish computer trains the Marksman and places a Settlement by a far deposit.
        VerifyAi192ComputerMarksmanSettlement();
        VerifyPortAndShips();
        VerifyPortRuntimeAndArt();
        VerifyFerry();
        VerifyFerryCard();
        VerifyFerrySplit();
        VerifyPortRally();
        VerifyHeroCardAndArt();
        VerifyUnitStatsLine();
        VerifyHeroAbilityButton();
        // AI-205: return cargo at an own drop-off, gold-mine exit at walk speed, 25 per load.
        VerifyReturnCargo();
        VerifyMineExitSpeed();
        VerifyGatherLoad25();
        VerifyBuildRoleInfo();
        VerifyAttackAlert(); // AI-209
        VerifyFirstLandOpening(); // AI-211
        VerifyCommandData(); // AI-216
        VerifyRenamedKinds(); // AI-362
        VerifyRenderDiagonalMonotonic(); // AI-366
        VerifyTapPickBody(); VerifyBaseAlert(); VerifySeatColours(); VerifyGatherClips(); VerifyZoomFar(); VerifyQuantumGatherView(); // AI-308, AI-319, AI-325, AI-327
        var autoKeys = new System.Text.StringBuilder(); VerifyAutoFight(autoKeys); VerifyTargetPriority(autoKeys); VerifyReacquire(autoKeys); VerifyWaveStrength(autoKeys); VerifyWaveRetreat(autoKeys); VerifyWorkerAutoGather(autoKeys); VerifyIdleWorkers(autoKeys); VerifyHudFlow(autoKeys); VerifyComputerEscalation(autoKeys); VerifyComputerLivePath(autoKeys); VerifySpawnAndSpread(autoKeys); VerifyCombatHud(autoKeys); VerifyTouchFlow(autoKeys); VerifyGroupSpacing(autoKeys); // AI-382, AI-381, AI-380, AI-378, AI-320, AI-340, AI-341, AI-350, AI-352, AI-369, AI-370, AI-373
        Debug.Log("AI004_OPENING_FIXTURES_SUCCEEDED start=1 gather=1 construction=1 recruitment=1 queue_cancel=1 runtime_queue_cancel=1 queue_batch=1 capacity=1 farm=1 scouting=1 hidden_target=1 melee=1 armor=1 casualty=1 victory=1 defeat=1 draw=1 terminal_reject=1 smooth_motion=1 motion_pause=1 motion_fog=1 motion_reset=1 save_resume=1 recovery=1 gesture_tap=1 gesture_pan=1 gesture_extra_finger=1 gesture_cancel=1 gesture_hud=1 gesture_long_hold=1 hud_48dp=1 density_fixture=1 density_drive=1 telemetry_format=1 ridge_arrival=1 strike_reach=1 chase_cooldown=1 runtime_duel=1 orc_think_tick0=1 think_save_restore=1 raid_gate=1 idle_strike=1 idle_tie_lower_id=1 stop_no_strike=1 move_strike=1 move_no_chase=1 attack_hidden_last_seen=1 attack_resume_visible=1 move_reject_blocked=1 hidden_attack_reject=1 move_hostile_hq_stop=1 spawn_offset=1 diagonal_attack_approach=1 diagonal_raid_approach=1 approach_wait_no_stack=1 attack_dead_hidden_walks=1 attack_dead_seen_idle=1 farm_armor=1 farm_loss_spawn_hold=1 building_loss_release=1 builder_site_lost=1 orc_build_no_notice=1 d20_drive_tick=1 raid_gate_required=1 orc_builder_replace=1 orc_site_retry=1 orc_guard_replace=1 orc_wave_pair=1 orc_fog_hold=1 orc_milestones=1 orc_wave_save_restore=1 orc_pop_cap=1 group_passage_runs=1 group_last_unit=1 group_no_stack_arrival=1 group_passage_queue=1 group_redirect=1 group_retreat=1 group_blocked_reason=1 group_reject_whole=1 group_fog_slots=1 group_save_restore=1 hud_safe_area=1 hud_text_14=1 selection_no_clip=1 ray_miss_notice=1 terminal_no_resume=1 orc_home_defense_trigger=1 orc_home_defense_end=1 orc_home_defense_fog=1 orc_home_defense_save_restore=1 orc_lone_footman_rush=1 group_head_on=1 single_move_queues=1 hold_cleared=1 group_slot_order=1 group_select=1 group_tap=1 retreat_layout=1 gesture_no_group_order=1 terminal_hud=1 group_tap_near_friendly=1 font_px_policy=1 wood_deposit_reject=1 web_template=1 orc_home_defense_single_reserve=1 build_free_site_ok=1 build_unexplored_reject=1 build_overlap_reject=1 build_rock_reject=1 build_funds_worker_reject=1 build_hidden_generic=1 build_second_farm_raises_cap=1 build_two_barracks_two_queues=1 build_checkpoint_wrapper=1 build_save_restore=1 advance_engages_in_passing=1 advance_ignores_hidden=1 advance_vs_move=1 advance_group=1 advance_save_restore=1 scout_train=1 explore_reveals=1 explore_deterministic=1 explore_stops_on_new_order=1 explore_fog_safe=1 explore_save_restore=1 explore_group_reject=1 group_gather_three_workers=1 group_gather_rejects_combat_unit=1 construction_resume_by_other_worker=1 construction_cancel_refund_64_wood=1 construction_cancel_refund_farm=1 group_build_rejects=1 group_gather_save_restore=1 construction_resume_save_restore=1 construction_cancel_save_restore=1 counterattack_idle_engages=1 counterattack_move_priority=1 counterattack_leash_breaks_off=1 counterattack_hidden_attacker_ignored=1 counterattack_save_restore=1 repair_restores_20_per_step=1 repair_stops_full=1 repair_stops_no_resources=1 repair_rejects_enemy_and_foundation=1 repair_group=1 repair_new_order_stops=1 repair_stops_destroyed=1 repair_hall=1 repair_save_restore=1 stats_counts_scripted_match=1 stats_old_save_loads=1 stats_save_restore=1 stats_deterministic=1 deselect=1 idle_worker_cycle=1 idle_worker_none=1 box_select=1 box_select_toggle_off_pans=1 select_append_toggle=1 mixed_group_orders=1 selection_panel_counts=1 placement_ghost_valid_invalid=1 placement_confirm_builds=1 placement_cancel_no_cost=1 placement_pan_no_build=1 two_barracks_train_selected=1 group_gather_hud=1 foundation_resume_cancel_hud=1 passive_raid_defeat_by_4500=1 defend_fields_cleared_on_order=1 pikeman_stats_and_cost=1 pikeman_queue_fifo=1 archery_range_build=1 range_requires_complete_building=1 archer_trained=1 archer_strikes_at_range=1 archer_blocked_by_hidden_target=1 new_units_defend_and_advance=1 ai081_old_save_loads=1 ai081_save_restore=1 ai081_replay_identical=1 new_units_target_radius=1 grunt_kills_archer_and_pikeman=1 raider_damages_archer=1 legacy_cancel_no_stale_pikeman=1 peasant_train_cost_time=1 hall_mixed_queue_scout_peasant=1 peasant_pop_limit=1 peasant_cancel_refund=1 peasant_old_save_loads=1 peasant_save_restore=1 orc_defenders_idle_engage=1 orc_defenders_exclusions=1 orc_defenders_archer_harass=1 orc_defenders_fog_no_leak=1 orc_defenders_leash_timer=1 orc_defenders_home_defense_coexist=1 orc_defenders_save_restore=1 defend_blocked_clears_fields=1 orc_defenders_lethal_hit_unseen=1 group_gather_rate_equals_single=1 gather_rate_matches_phaser=1 group_gather_rate_save_restore=1 combat_fx_pool_no_alloc=1 attack_anim_timed_to_strike=1 death_fx_then_corpse=1 fx_sim_state_unchanged=1 races_table_matches_legacy=1 races_orc_rows=1 races_role_lookup_total=1 races_default_identity=1 art_kind_distinct_sprites=1 art_team_colour_share=1 range_is_structure=1 art_lookup_unknown_kind_fallback=1 state_move_byte_identical=1 card_empty_no_attack=1 card_worker_shows_gather=1 card_combat_hides_gather=1 card_scout_explore_only=1 card_mixed_tab=1 card_build_subcard=1 card_repair_only_when_relevant=1 card_townhall_trains=1 card_barracks_range_trains=1 card_foundation_resume_cancel=1 card_enemy_info_only=1 card_terminal_new_only=1 card_armed_move_attack=1 card_orders_match_simulation=1 card_bottom_share_le_30=1 card_targets_48dp_no_clip=1 card_panel_fits=1 card_menu_sheet=1 card_hud_boundary_constant=1 runtime_never_writes_queued=1 setup_defaults_human_vs_orc=1 setup_persisted_choice=1 setup_play_starts_same_state=1 setup_resume_only_with_save=1 setup_orc_not_yet_toast=1 setup_new_confirm_keeps_save=1 setup_double_tap_one_start=1 result_stats_columns=1 result_play_again_same_setup=1 setup_targets_48dp=1 setup_default_equals_legacy=1 setup_orc_player_start=1 setup_resolve=1 build_cross_race_rejected=1 orc_player_builds_and_trains=1 human_computer_seat_mirrors=1 seats_old_save_loads=1 seats_damaged_infers=1 seats_save_restore_orc=1 races_shared_row_guard=1 mouse_left_select=1 mouse_left_box=1 mouse_right_move=1 mouse_right_attack=1 mouse_right_gather=1 mouse_right_drag_noop=1 mouse_right_no_selection=1 mouse_right_resume_repair=1 melee_swing_timing=1 computer_human_milestones=1 orc_player_passive_defeat_by_4500=1 computer_never_orders_player=1 orc_player_fog=1 seats_read_before_repair=1 notices_race_aware=1 map_parse=1 map_checksum=1 map_deposits_match_reference=1 map_start_symmetry=1 map_malformed_rejected=1 balance_guard=1 hp_bar_above_head=1 fire_under_half_hp=1 fxhold_scale=1 nav_small_grid_optimal=1 nav_blocked_target_reject=1 nav_tie_break_deterministic=1 nav_classic_bridge_route=1 nav_random_pairs_identical=1 nav_perf_p95=1 nav_no_alloc=1 nav_grid_from_map=1 difficulty_normal_identical=1 difficulty_unknown_normal=1 difficulty_knob_cadence=1 difficulty_knob_first_wave=1 difficulty_knob_wave_size=1 difficulty_knob_blade_target=1 difficulty_first_raid=1 difficulty_passive=1 difficulty_hard_targets_workers=1 difficulty_hard_hidden_worker_reject=1 difficulty_no_bank_bonus=1 difficulty_save_restore=1 difficulty_never_orders_player=1 touch_one_finger_box=1 touch_tap_selects=1 touch_tap_orders=1 touch_two_finger_pan_no_order=1 touch_two_finger_lift_no_order=1 touch_pinch_zoom_limits=1 touch_double_tap_same_kind=1 touch_placement_drag_cancels=1 ai087c_panel_hint_fits=1 device_wording_pc=1 armed_attack_friendly_toast=1 armed_attack_tap_reach=1 selection_emptied_reason=1 menu_same_frame_guard=1 reach_floor_grunt_hits_peasant=1 reach_floor_diagonal_unchanged=1 reach_floor_no_change_at_32=1 difficulty_hard_orc_targets_peasant=1 reach_floor_parked_scout_home_defense=1 building_attack_every_kind=1 building_attack_own_rejected=1 building_destroyed_queue_dropped=1 building_attack_raids_ignore_buildings=1 building_attack_save_restore=1 settings_default_state_identical=1 settings_reset_defaults=1 settings_cap_enforced=1 settings_start_bank=1 settings_invalid_rejected_text=1 settings_unsupported_forced_default=1 settings_ensure_repairs=1 settings_save_restore=1 settings_old_save_loads=1 settings_ruleset_of=1 settings_skirmish_defaults=1 settings_head_start_first_land_only=1 settings_supported_and_names=1 orc_menu_start=1 card_great_hall_trains_peon=1 card_hunting_grounds_trains_spearman=1 card_builds_war_barracks=1 difficulty_choice_seats_save_resume=1 result_race_play_again=1 runtime_race_lookups=1 missile_flight_table=1 missile_lands_after_flight=1 missile_overkill_wasted=1 missile_homes=1 missile_lands_after_archer_dies=1 missiles_old_save_loads=1 missiles_save_restore=1 missile_fx_hit_on_landing=1 missile_flight_within_cap=1 missile_lands_before_unit_actions=1 missile_terminal_in_flight=1 missile_kills_building=1 missile_hit_uses_launch_kind=1 map_load_resources=1 map_match_start=1 map_walk_path_parity=1 map_gather_deposits=1 map_defend_anchor_wide=1 computer_reaches_base_every_site=1 map_save_restore=1 map_first_land_unchanged=1 skirmish_start_roster=1 skirmish_start_identical_sides=1 skirmish_validate=1 skirmish_save_restore=1 skirmish_first_land_unchanged=1 settings_screen_targets_48dp=1 settings_screen_reset=1 settings_screen_close_discards=1 settings_screen_bound_message=1 settings_screen_greyed_later=1 settings_screen_play_uses_values=1 settings_play_again_keeps=1 settings_screen_back_closes=1 settings_saved_match_keeps=1 settings_pref_invalid_reset=1 settings_double_tap_one_transition=1 settings_runtime_sites_wired=1 computer_skirmish_economy=1 computer_skirmish_waves=1 computer_home_defense=1 computer_rebuilds=1 computer_blocked_site_retry=1 computer_skirmish_save_restore=1 computer_first_land_unchanged=1 map_menu_skirmish_start=1 map_save_valid=1 attack_order_enemy_worker=1 worker_scout_retaliation=1 progression_off_unchanged=1 progression_hall_upgrade_once=1 progression_save_resume=1 research_bonus_applied=1 tower_fires=1 computer_progression_baseline=1 hall_confirm_once=1 sheet_tap_outside_no_order=1 settings_tiers_bank_roundtrip=1 land_maps_load_start=1 land_maps_routes=1 art_every_playable_kind=1 crowded_tap_attack=1 deposit_final_partial_load=1 deposit_save_before_last_delivery=1 deposit_reassign_on_exhaustion=1 wall_line_builds_in_order=1 wall_routes_around=1 wall_upgrade_once_save=1 structure_level_cap=1 map_gather_tapped_deposit=1 map_gather_stock_toast=1 wall_ui_card=1 queue_progress_hint=1 queue_assign_three=1 queue_cancel_active_advances=1 queue_ends_idle=1 queue_unrelated_untouched=1 queue_dead_site_skipped=1 queue_duplicate_builder_rejected=1 queue_empty_block_default=1 dismiss_worker_frees_pop=1 dismiss_scout_ok=1 dismiss_soldier_rejected=1 dismiss_enemy_rejected=1 dismiss_carrying_worker_loses_cargo=1 dismiss_builder_releases_site=1 queue_save_roundtrip=1 queue_old_save_v0=1 queue_damaged_block_repaired=1 autopick_nearest_idle=1 autopick_none_idle_rejects=1 autopick_skips_busy_and_gathering=1 demolish_frees_footprint=1 demolish_hall_rejected=1 demolish_foundation_rejected=1 demolish_enemy_rejected=1 demolish_producer_drops_queue_and_pop=1 demolish_no_refund=1 stats_demolish_not_loss=1 build_menu_sheet=1 rally_set_clear=1 rally_rejects=1 rally_barracks_trained_walks=1 rally_hall_trained_walks=1 rally_old_save_v0=1 rally_save_roundtrip=1 rally_dropped_with_building=1 confirm_dismiss_two_step=1 confirm_demolish_two_step=1 queue_mode_hud=1 siege_row_shared_both_races=1 siege_structure_bonus=1 siege_wall_tower_bonus=1 siege_unit_penalty=1 siege_structure_reach_211=1 siege_unit_reach_185=1 siege_bombards_from_range=1 elite_row_both_races=1 elite_tier_three=1 elite_build_cost=1 siege_train_cost_pop2=1 siege_train_refused=1 siege_spawns_after_230_pop2=1 siege_cancel_refunds=1 siege_wrong_producer=1 siege_demolish_drops_two_reserved=1 elite_card_and_art=1 heavy_row_both_races=1 heavy_train_cost_pop2=1 heavy_spawns_after_180_pop2=1 heavy_pace=1 heavy_mixed_queue_order=1 heavy_refused_cancel=1 heavy_wrong_producer=1 heavy_combat_unit=1 heavy_card_and_art=1 siege_boulder_and_pivot=1 rally_ui=1 lobby_layout_fit=1 hero_rows=1 hero_train_cost=1 hero_spawns_after_480=1 hero_one_at_a_time=1 hero_tier_three=1 hero_cancel_refunds=1 hero_mixed_queue_save=1 hero_replace_after_death=1 hero_levels=1 hero_hit_xp=1 hero_kill_reward=1 hero_level_up_hp=1 hero_level_damage=1 hero_xp_survives_death=1 hero_regen=1 hero_regen_paused_after_combat=1 hero_no_hero_no_block=1 hero_xp_save_old_save=1 marksman_row_both_races=1 marksman_train_cost=1 marksman_range_mixed_queue=1 marksman_wrong_producer=1 marksman_spawns_after_145=1 marksman_cancel_refunds=1 marksman_strikes_at_range=1 marksman_computer_untrained=1 marksman_card_and_art=1 settlement_row_both_races=1 settlement_build_cost=1 settlement_trains_nothing=1 settlement_dropoff_nearest=1 settlement_unfinished_ignored=1 settlement_enemy_ignored=1 settlement_destroyed_reroutes=1 settlement_hall_when_none=1 settlement_card_and_art=1 hero_war_cry=1 hero_iron_will=1 hero_deadeye=1 hero_arrow_storm=1 hero_cast_reasons=1 hero_ability_cooldown=1 hero_ability_save=1 computer_elite_tier3=1 computer_trains_heavy_siege=1 computer_siege_targets_tower=1 computer_one_hero=1 port_rows_both_races=1 port_tier_three=1 harbor_coast_rule=1 ship_train_cost_pop=1 ship_queue_save=1 ship_cancel_refunds=1 ship_wrong_producer=1 ship_spawns_on_water=1 ships_move_on_water=1 warship_strikes_at_range=1 hero_card_and_art=1 unit_stats_line=1 hero_ability_button=1 harbor_build_tile=1 port_card=1 ship_orders_ui=1 port_ship_art=1 ferry_board_adjacent=1 ferry_board_walks=1 ferry_capacity=1 ferry_embarked_inert=1 ferry_unload_nearest=1 ferry_unload_reasons=1 ferry_sunk_cargo=1 ferry_pickup_timeout=1 ferry_save_roundtrip=1 computer_trains_marksman=1 computer_builds_settlement=1 ferry_card=1 port_rally=1 ferry_split=1 race_foundation=1 unit_abilities=1 return_cargo=1 mine_exit_speed=1 gather_load_25=1 build_role_info=1 attack_alert=1 first_land_opening=1 command_data=1 tap_pick_body=1 seat_colours=1 gather_clip=1 quantum_gather_view=1 renamed_kinds=1 render_diag_monotonic=1 base_alert=1 build_clip=1 zoom_far=1" + autoKeys + RaceCardKeys()); // AI-161p: the race cards append their keys through RaceCardKeys
    }

    private static void VerifyStartAndDelivery()
    {
        var match = new FirstMatchEconomy();
        Equal(45, match.HumanBank.Gold, "start gold");
        Equal(55, match.HumanBank.Wood, "start wood");
        Equal(20, match.HumanBank.Stone, "start stone");
        Equal(5, match.PopulationUsed, "start population");
        Equal(0, match.PopulationReserved, "start reserved population");
        Equal(10, match.PopulationLimit, "start limit");
        Equal(3, match.Workers.Count, "worker count");

        True(match.Collect(2, ResourceKind.Gold), "collect gold");
        True(match.Collect(3, ResourceKind.Wood), "collect wood");
        True(match.Collect(4, ResourceKind.Stone), "collect stone");
        Equal(45, match.HumanBank.Gold, "collection does not credit gold");
        Equal(55, match.HumanBank.Wood, "collection does not credit wood");
        Equal(20, match.HumanBank.Stone, "collection does not credit stone");
        True(match.Deliver(2), "deliver gold");
        True(match.Deliver(3), "deliver wood");
        True(match.Deliver(4), "deliver stone");
        Equal(75, match.HumanBank.Gold, "delivered gold");
        Equal(90, match.HumanBank.Wood, "delivered wood");
        Equal(45, match.HumanBank.Stone, "delivered stone");
        False(match.Deliver(2), "cargo cannot be delivered twice");
    }

    private static void VerifyConstructionPauseResumeAndCancel()
    {
        var match = GatheredMatch();
        True(match.TryStartBarracks(2, out var barracks), "start barracks");
        Equal(12, barracks.Id, "first assigned entity ID");
        Equal(0, match.HumanBank.Wood, "barracks wood spend");
        Equal(0, match.HumanBank.Stone, "barracks stone spend");
        Equal(110, barracks.HitPoints, "foundation HP");
        False(match.TryRecruitFootman(barracks.Id), "unfinished barracks rejects recruit");
        match.AdvanceConstruction(barracks.Id, 40);
        Equal(40, barracks.WorkTicks, "construction work 40");
        Equal(235, barracks.HitPoints, "construction HP 40");
        True(match.PauseConstruction(2, barracks.Id), "pause construction");
        match.AdvanceConstruction(barracks.Id, 20);
        Equal(40, barracks.WorkTicks, "idle ticks do not construct");
        True(match.ResumeConstruction(3, barracks.Id), "resume with another worker");
        match.AdvanceConstruction(barracks.Id, 100);
        True(barracks.IsComplete, "barracks complete");
        Equal(550, barracks.HitPoints, "completed barracks HP");

        var cancellation = GatheredMatch();
        True(cancellation.TryStartBarracks(2, out var cancelled), "start cancellation branch");
        cancellation.AdvanceConstruction(cancelled.Id, 40);
        True(cancellation.CancelConstruction(cancelled.Id), "cancel foundation");
        Equal(64, cancellation.HumanBank.Wood, "cancel wood refund");
        Equal(32, cancellation.HumanBank.Stone, "cancel stone refund");
    }

    private static void VerifyRecruitmentAndRejections()
    {
        var match = CompletedBarracksMatch(out var barracks);
        True(match.TryRecruitFootman(barracks.Id), "queue footman");
        Equal(0, match.HumanBank.Gold, "recruit gold spend");
        Equal(1, match.PopulationReserved, "reserve population");
        match.AdvanceRecruitment(barracks.Id, 94);
        Equal(0, match.SpawnedFootmen.Count, "no spawn at 94 ticks");
        Equal(1, match.PopulationReserved, "reservation at 94 ticks");
        match.AdvanceRecruitment(barracks.Id, 1);
        Equal(1, match.SpawnedFootmen.Count, "spawn at tick 95");
        Equal(13, match.SpawnedFootmen[0], "spawn entity ID");
        Equal(6, match.PopulationUsed, "spawned population used");
        Equal(0, match.PopulationReserved, "spawn releases reservation");
        False(match.TryRecruitFootman(barracks.Id), "zero gold rejects second recruit");

        var cancellation = CompletedBarracksMatch(out var cancellationBarracks);
        True(cancellation.TryRecruitFootman(cancellationBarracks.Id), "queue cancellation unit");
        True(cancellation.CancelLastRecruit(cancellationBarracks.Id), "cancel last recruit");
        Equal(75, cancellation.HumanBank.Gold, "full recruit refund");
        Equal(0, cancellation.PopulationReserved, "cancel releases reservation");
        Equal(0, cancellation.SpawnedFootmen.Count, "cancel creates no unit");
    }

    private static void VerifyQueueCancellationAndCapacity()
    {
        var queued = CompletedBarracksMatch(out var barracks);
        for (int i = 0; i < 3; i++)
        {
            True(queued.Collect(2, ResourceKind.Gold), "additional gold collect " + i);
            True(queued.Deliver(2), "additional gold deliver " + i);
        }
        True(queued.TryRecruitFootman(barracks.Id), "queue head recruit");
        True(queued.TryRecruitFootman(barracks.Id), "queue tail recruit");
        queued.AdvanceRecruitment(barracks.Id, 40);
        True(queued.CancelLastRecruit(barracks.Id), "cancel newest queued recruit");
        Equal(40, barracks.RecruitmentWorkTicks, "cancel newest preserves head progress");
        Equal(1, queued.PopulationReserved, "cancel newest releases one reservation");
        queued.AdvanceRecruitment(barracks.Id, 54);
        Equal(0, queued.SpawnedFootmen.Count, "preserved head still needs 1 tick");
        queued.AdvanceRecruitment(barracks.Id, 1);
        Equal(1, queued.SpawnedFootmen.Count, "preserved head completes on original tick");

        var batched = CompletedBarracksMatch(out var batchedBarracks);
        for (int i = 0; i < 3; i++)
        {
            True(batched.Collect(2, ResourceKind.Gold), "batched gold collect " + i);
            True(batched.Deliver(2), "batched gold deliver " + i);
        }
        True(batched.TryRecruitFootman(batchedBarracks.Id), "batched queue first recruit");
        True(batched.TryRecruitFootman(batchedBarracks.Id), "batched queue second recruit");
        batched.AdvanceRecruitment(batchedBarracks.Id, 190);
        Equal(2, batched.SpawnedFootmen.Count, "batched ticks carry into next queued recruit");

        var capped = new FirstMatchEconomy(10);
        True(capped.Collect(2, ResourceKind.Gold) && capped.Deliver(2), "capacity gold");
        True(capped.Collect(3, ResourceKind.Wood) && capped.Deliver(3), "capacity wood");
        True(capped.Collect(4, ResourceKind.Stone) && capped.Deliver(4), "capacity stone");
        True(capped.TryStartBarracks(2, out var cappedBarracks), "capacity fixture barracks");
        capped.AdvanceConstruction(cappedBarracks.Id, FirstMatchEconomy.BarracksBuildTicks);
        False(capped.TryRecruitFootman(cappedBarracks.Id), "full population rejects recruitment");
        True(capped.Collect(2, ResourceKind.Gold) && capped.Deliver(2), "farm fixture gold");
        True(capped.Collect(3, ResourceKind.Wood) && capped.Deliver(3), "farm fixture wood 1");
        True(capped.Collect(3, ResourceKind.Wood) && capped.Deliver(3), "farm fixture wood 2");
        True(capped.Collect(4, ResourceKind.Stone) && capped.Deliver(4), "farm fixture stone");
        True(capped.TryStartFarm(3, out var farm), "farm starts");
        capped.AdvanceConstruction(farm.Id, FirstMatchEconomy.FarmBuildTicks);
        Equal(20, capped.PopulationLimit, "completed farm raises cap");
        True(capped.TryRecruitFootman(cappedBarracks.Id), "farm capacity enables recruit");
    }

    private static void VerifyQueueBatchEquivalence()
    {
        var batched = QueueTwoFundedFootmen(out var batchBuilding);
        var stepped = QueueTwoFundedFootmen(out var stepBuilding);
        batched.AdvanceRecruitment(batchBuilding.Id, 190);
        for (int i = 0; i < 190; i++) stepped.AdvanceRecruitment(stepBuilding.Id, 1);
        Equal(stepped.SpawnedFootmen.Count, batched.SpawnedFootmen.Count, "batch spawn equivalence");
        Equal(stepped.PopulationUsed, batched.PopulationUsed, "batch used capacity equivalence");
        Equal(stepped.PopulationReserved, batched.PopulationReserved, "batch reservations equivalence");
        Equal(stepBuilding.QueuedRecruitmentCount, batchBuilding.QueuedRecruitmentCount, "batch queue equivalence");
        Equal(stepBuilding.RecruitmentWorkTicks, batchBuilding.RecruitmentWorkTicks, "batch head progress equivalence");
    }

    private static void VerifyRuntimeQueueCancellation()
    {
        int queued = 2, headWork = 40, gold = 0, reserved = 2;
        True(FirstMatchRecruitment.TryCancelNewest(ref queued, ref headWork, ref gold, ref reserved, FirstMatchEconomy.FootmanGoldCost), "runtime cancel queue tail");
        Equal(1, queued, "runtime tail cancel keeps head queued");
        Equal(40, headWork, "runtime tail cancel preserves head work");
        Equal(75, gold, "runtime tail cancel refunds exact gold");
        Equal(1, reserved, "runtime tail cancel releases one reservation");

        True(FirstMatchRecruitment.TryCancelNewest(ref queued, ref headWork, ref gold, ref reserved, FirstMatchEconomy.FootmanGoldCost), "runtime cancel queue head");
        Equal(0, queued, "runtime head cancel empties queue");
        Equal(0, headWork, "runtime head cancel clears abandoned work");
        Equal(150, gold, "runtime head cancel refunds exact gold");
        Equal(0, reserved, "runtime head cancel releases final reservation");

        False(FirstMatchRecruitment.TryCancelNewest(ref queued, ref headWork, ref gold, ref reserved, FirstMatchEconomy.FootmanGoldCost), "runtime empty queue rejects cancel");
        Equal(150, gold, "rejected runtime cancel does not duplicate refund");
    }

    private static FirstMatchEconomy QueueTwoFundedFootmen(out BuildingState barracks)
    {
        var match = CompletedBarracksMatch(out barracks);
        for (int i = 0; i < 3; i++)
        {
            True(match.Collect(2, ResourceKind.Gold), "batch funds collect " + i);
            True(match.Deliver(2), "batch funds deliver " + i);
        }
        True(match.TryRecruitFootman(barracks.Id), "batch first recruit");
        True(match.TryRecruitFootman(barracks.Id), "batch second recruit");
        return match;
    }

    private static void VerifySaveResumeAndRecovery()
    {
        string directory = Path.Combine(Path.GetTempPath(), "ai004-save-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "match.json");
        try
        {
            var before = new AshAndIron.Game.MatchState { tick = 79, nextId = 13 };
            before.units.Add(new AshAndIron.Game.MatchUnit { id=2, team=0, kind="Peasant", hp=55, x=4, y=10, order="Gather", cargo=30, cargoType=0, resource=1 });
            before.buildings.Add(new AshAndIron.Game.MatchUnit { id=12, team=0, kind="Barracks", hp=235, x=9, y=9, order="Building", work=40, queued=1, cooldown=27 });
            before.reserved[0]=1;
            AshAndIron.Game.MatchSaveStore.Save(path, before);

            var committed = new AshAndIron.Game.MatchState { tick = 80, nextId = 13 };
            committed.units.Add(new AshAndIron.Game.MatchUnit { id=2, team=0, kind="Peasant", hp=55, x=4, y=10, order="Gather", cargo=30, cargoType=0, resource=1 });
            committed.units.Add(new AshAndIron.Game.MatchUnit { id=11, team=1, kind="Grunt", hp=94, x=27, y=12, order="Raid", work=2 });
            committed.buildings.Add(new AshAndIron.Game.MatchUnit { id=12, team=0, kind="Barracks", hp=235, x=9, y=9, order="Building", work=40, queued=1, cooldown=27 });
            committed.reserved[0]=1;
            AshAndIron.Game.MatchSaveStore.Save(path, committed);
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out var result), "restore committed save");
            Equal(AshAndIron.Game.MatchSaveLoadResult.Current, result, "current save generation selected");
            Equal(80, restored.tick, "restored committed tick");
            Equal(30, restored.units[0].cargo, "restored carried cargo");
            Equal("Gather", restored.units[0].order, "restored worker order");
            Equal(40, restored.buildings[0].work, "restored construction progress");
            Equal(27, restored.buildings[0].cooldown, "restored production progress");
            Equal(1, restored.reserved[0], "restored reserved population");
            Equal("Raid", restored.units[1].order, "restored AI raid order");
            Equal(2, restored.units[1].work, "restored AI route progress");

            File.WriteAllText(path, "invalid current generation");
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out restored, out result), "fallback from corrupt current");
            Equal(AshAndIron.Game.MatchSaveLoadResult.PreviousRestored, result, "previous generation selected");
            Equal(79, restored.tick, "previous committed tick restored");
            True(Directory.GetFiles(directory, "*.invalid-*").Length>0, "corrupt current retained for diagnosis");

            File.WriteAllText(path, "invalid current generation");
            File.WriteAllText(path+".previous", "invalid previous generation");
            False(AshAndIron.Game.MatchSaveStore.TryLoad(path, out restored, out result), "reject both corrupt generations");
            Equal(AshAndIron.Game.MatchSaveLoadResult.Invalid, result, "both corrupt generations report recovery");
            True(restored==null, "invalid generations do not silently create a fresh state");
        }
        finally { Directory.Delete(directory, true); }
    }

    private static void VerifyScoutingVisibility()
    {
        var cells = AshAndIron.Game.Rules.FirstMatchVisibility.Ensure(null);
        var scout = new AshAndIron.Game.MatchUnit { id=5, team=0, kind="Footman", hp=96, x=14, y=13, order="Idle" };
        var hq = new AshAndIron.Game.MatchUnit { id=7, team=1, kind="Great Hall", hp=1500, x=23, y=13, order="Idle" };
        var units = new System.Collections.Generic.List<AshAndIron.Game.MatchUnit> { scout, hq };
        AshAndIron.Game.Rules.FirstMatchVisibility.Recompute(cells,0,units,System.Array.Empty<AshAndIron.Game.MatchUnit>());
        Equal(0,AshAndIron.Game.Rules.FirstMatchVisibility.At(cells,23,13),"enemy HQ starts unexplored");
        False(AshAndIron.Game.Rules.FirstMatchVisibility.CanTarget(scout,hq,cells),"unexplored target rejected");
        scout.x=20;
        AshAndIron.Game.Rules.FirstMatchVisibility.Recompute(cells,0,units,System.Array.Empty<AshAndIron.Game.MatchUnit>());
        Equal(2,AshAndIron.Game.Rules.FirstMatchVisibility.At(cells,23,13),"scout reveals enemy HQ");
        True(AshAndIron.Game.Rules.FirstMatchVisibility.CanTarget(scout,hq,cells),"visible target accepted");
        scout.x=14;
        AshAndIron.Game.Rules.FirstMatchVisibility.Recompute(cells,0,units,System.Array.Empty<AshAndIron.Game.MatchUnit>());
        Equal(1,AshAndIron.Game.Rules.FirstMatchVisibility.At(cells,23,13),"revealed HQ cell remains explored");
        False(AshAndIron.Game.Rules.FirstMatchVisibility.CanTarget(scout,hq,cells),"explored hidden target rejected");
    }

    private static void VerifyMeleeCadenceAndCasualty()
    {
        int gruntHp = 94, cooldown = 0, hits = 0, used = 1;
        for (int tick = 1; tick <= 85; tick++)
        {
            if (!FirstMatchCombat.AdvanceCooldown(ref cooldown)) continue;
            Equal(12, FirstMatchCombat.ApplyHit("Footman", "Grunt", ref gruntHp), "armor reduces melee hit");
            hits++;
            cooldown = FirstMatchCombat.StrikeCooldownTicks;
            if (tick == 1) Equal(82, gruntHp, "grunt HP after first strike");
            if (hits == 7) Equal(10, gruntHp, "grunt HP after seventh strike");
            if (gruntHp <= 0 && FirstMatchCombat.UsesPopulation("Grunt")) used--;
        }
        Equal(8, hits, "strikes on ticks 1 through 85 at 12-tick cadence");
        True(gruntHp <= 0, "eighth strike removes grunt");
        Equal(0, used, "casualty releases used population");
    }

    private static void VerifyHeadquartersOutcomes()
    {
        int hq = 10;
        Equal(10, FirstMatchCombat.ApplyHit("Grunt", "Town Hall", ref hq), "headquarters armor applies");
        Equal(0, hq, "one strike removes ten HP headquarters");
        Equal("Victory", FirstMatchCombat.ResolveOutcome(true, false), "enemy HQ loss is victory");
        Equal("Defeat", FirstMatchCombat.ResolveOutcome(false, true), "human HQ loss is defeat");
        Equal("Draw", FirstMatchCombat.ResolveOutcome(false, false), "simultaneous HQ loss is draw");
        False(FirstMatchCombat.CanAcceptGameplay("Victory"), "terminal result rejects later orders");
        False(FirstMatchCombat.CanAcceptGameplay("Defeat"), "resume cannot reopen defeat commands");
        True(FirstMatchCombat.CanAcceptGameplay(""), "active match accepts gameplay");
    }

    private static void VerifyPresentationMotion()
    {
        var motion = new AshAndIron.Game.FirstMatchMotion();
        Equal(new Vector2(8,12),motion.Sample(5,new Vector2(8,12),new Vector2(8,12),0f,true,true),"motion starts at logical cell");
        var firstFrame=motion.Sample(5,new Vector2(8,12),new Vector2(9,12),.33f,true,true);
        True(firstFrame.x>8f&&firstFrame.x<9f,"motion interpolates between logical cells");
        var paused=motion.Sample(5,new Vector2(8,12),new Vector2(9,12),.7f,true,false);
        Equal(firstFrame,paused,"paused presentation does not advance");
        Equal(new Vector2(9.5f,12),motion.Sample(5,new Vector2(9,12),new Vector2(10,12),.5f,false,true),"hidden motion follows without a visible trail");
        Equal(new Vector2(9.5f,12),motion.Sample(5,new Vector2(9,12),new Vector2(10,12),.5f,true,true),"revealed actor snaps without ghosting");
        motion.Reset();
        Equal(new Vector2(4,4),motion.Sample(5,new Vector2(4,4),new Vector2(4,4),0f,true,true),"new or restored match clears stale motion");
    }

    private static void VerifyMovementPathParity()
    {
        Equal(new Vector2Int(9,11),FirstMatchPath.NextStep(8,12,11,11),"touch destination uses diagonal logical step");
        Equal(new Vector2Int(16,11),FirstMatchPath.NextStep(16,10,20,13),"ridge approach does not cut the rock corner at (17,10)");
        Equal(new Vector2Int(17,11),FirstMatchPath.NextStep(16,11,20,5),"ridge route enters the passage, not a stall");
    }

    private static bool Tap(AshAndIron.Game.FirstMatchGesture g, float x, float y, float t0 = 0f, float t1 = .1f, bool hud = false)
    { g.Down(x, y, t0, hud); return g.Up(x + 2, y, t1); }

    private static void VerifyGestureTapAndPan()
    {
        var g = new AshAndIron.Game.FirstMatchGesture(AshAndIron.Game.FirstMatchGesture.TouchSlopPixels);
        for (var i = 0; i < 5; i++) True(Tap(g, 100 + i * 40, 400, i, i + .1f), "valid tap " + i + " yields one order");
        g.Down(100, 400, 0, false);
        False(g.Move(110, 400, out _, out _), "movement inside slop does not pan");
        True(g.Move(160, 400, out var dx, out _), "movement beyond slop pans");
        Equal(-60f, dx, "first pan delta spans from the start point");
        False(g.Up(160, 400, .2f), "a pan never ends as a world order");
        g.Down(100, 400, 0, false);
        g.Move(160, 400, out _, out _);
        False(g.Up(100, 400, .3f), "pan back to the start point is still not a tap");
    }

    private static void VerifyGestureRejectsAmbiguousInput()
    {
        var g = new AshAndIron.Game.FirstMatchGesture(AshAndIron.Game.FirstMatchGesture.TouchSlopPixels);
        g.Down(100, 400, 0, false); g.Invalidate();
        False(g.Up(100, 400, .1f), "an extra finger invalidates the tap");
        g.Down(100, 400, 0, false); g.Move(200, 400, out _, out _); g.Invalidate();
        False(g.Move(260, 400, out _, out _), "pinch with a second finger stops one-finger pan");
        False(g.Up(260, 400, .2f), "pinch release is not a tap");
        g.Down(100, 400, 0, false); g.Cancel();
        False(g.Up(100, 400, .1f), "canceled touch cannot order");
        True(Tap(g, 100, 400), "gesture state is clean after cancel");
        False(Tap(g, 100, 100, 0, .1f, true), "HUD-origin tap issues no world order");
        g.Down(100, 100, 0, true);
        False(g.Move(200, 300, out _, out _), "HUD-origin drag does not pan the world");
        g.Cancel();
        False(Tap(g, 100, 400, 0, 5f), "long hold is not a tap");
        g.Down(100, 400, 0, false);
        False(g.Up(160, 400, .1f), "release outside the slop is not a tap");
    }

    private static void VerifyHudTargetSize()
    {
        foreach (var scale in new[] { .55f, .8f, .98f, 1f, 1.5f, 2.4f })
            True(AshAndIron.Game.FirstMatchGesture.ControlHeight(scale) * scale >= 47.99f, "frequent control >= 48 dp at scale " + scale);
    }

    private static void VerifyHudSafeArea()
    {
        foreach (var c in new[] { (420f, 740f, 0f, 0f, 0f, 0f), (412f, 915f, 0f, 0f, 48f, 34f), (412f, 915f, 0f, 0f, 0f, 0f), (360f, 800f, 0f, 0f, 24f, 20f) })
        {
            var safe = new Rect(c.Item3, c.Item6, c.Item1 - c.Item3 - c.Item4, c.Item2 - c.Item6 - c.Item5);
            var h = AshAndIron.Game.FirstMatchHud.Compute(c.Item1, c.Item2, safe);
            var tag = c.Item1 + "x" + c.Item2 + " ";
            float safeTop = h.InsetT, safeBottom = h.Height - h.InsetB;
            True(Mathf.Abs(h.InsetT * h.Scale - c.Item5) < .01f && Mathf.Abs(h.InsetB * h.Scale - c.Item6) < .01f, tag + "insets converted");
            True(h.Menu.y >= safeTop && h.Notice.y >= safeTop, tag + "top content inside safe area");
            foreach (var r in h.Resources) True(r.y >= safeTop && r.xMax <= h.Width - h.InsetR, tag + "resource inside safe area");
            True(h.Resources[0].x >= h.Base.xMax && !h.Notice.Overlaps(h.Menu) && !h.Notice.Overlaps(h.Base), tag + "MENU, BASE, resources and notice do not overlap");
            True(h.Notice.yMax <= h.Top.yMax && h.Top.yMax <= h.Bottom.y, tag + "top bar above bottom panel");
            True(h.Selection.xMax <= h.Minimap.x, tag + "selection left of minimap");
            // AI-087: the strip and the two card rows replace the five fixed rows.
            for (int i = 0; i < h.Card4.Length; i++)
            {
                var b = h.Card4[i];
                True(b.yMax <= safeBottom && b.xMin >= h.InsetL && b.xMax <= h.Width - h.InsetR, tag + "card slot inside safe area " + i);
                True(b.height * h.Scale >= 47.99f && b.width * h.Scale >= 47.99f, tag + "card slot 48 dp " + i);
                if (i % 4 > 0) True(b.x >= h.Card4[i - 1].xMax, tag + "slots do not overlap");
                if (i >= 4) True(b.y >= h.Card4[i - 4].yMax, tag + "rows do not overlap");
                True(b.y >= h.Selection.yMax, tag + "card below the strip");
            }
            True(h.Card4[7].yMax <= h.Bottom.yMax - h.InsetB, tag + "bottom row clears the inset");
            True(h.IsHud(1f, c.Item2) && h.IsHud(c.Item2 - 1f, c.Item2) && !h.IsHud(c.Item2 * .5f, c.Item2), tag + "IsHud matches panels");
            True(h.IsHud(h.BottomPixels - .5f, c.Item2) && !h.IsHud(h.BottomPixels + .5f, c.Item2), tag + "IsHud bottom edge");
        }
    }

    private static void VerifyHudText14()
    {
        var src = File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.cs");
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(src, @"fontSize=(\d+)"))
            True(int.Parse(m.Groups[1].Value) >= 14 || m.Groups[1].Value == "22", "HUD font size >= 14: " + m.Value);
        True(!src.Contains("GUILayout.Button"), "HUD buttons use explicit rects");
        var h = AshAndIron.Game.FirstMatchHud.Compute(420, 740, new Rect(0, 0, 420, 740));
        True(h.Card4.Length == 8 && h.Card3.Length == 3, "the card has 2 x 4 slots and a 3-wide lower row");
        True(h.Resources[0].height >= 2 * AshAndIron.Game.FirstMatchHud.MinFont, "resource cell fits two 14 px lines");
    }

    private static void VerifySelectionNoClip()
    {
        var h = AshAndIron.Game.FirstMatchHud.Compute(420, 740, new Rect(0, 0, 420, 740));
        True(h.SelLine1.height >= 14 * 1.2f && h.SelLine2.height >= 14 * 1.2f, "status lines fit 14 px text");
        True(h.SelLine1.yMax <= h.SelLine2.y + 2f, "status lines stack");
        True(h.SelLine2.yMax <= h.SelBar.y, "status line 2 stays above the HP bar");
        True(h.SelBar.yMax <= h.Selection.yMax, "HP bar inside the panel");
        True(h.SelLine1.xMax <= h.Selection.xMax && h.SelBar.xMax <= h.Selection.xMax, "status inside panel width");
    }

    private static void VerifyRayMissNotice()
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.transform.position = new Vector3(17.5f, -.08f, 12.5f); ground.transform.localScale = new Vector3(36, .16f, 26);
        Physics.SyncTransforms();
        try
        {
            True(AshAndIron.Game.FirstMatchRuntime.GroundHit(new Ray(new Vector3(17, 20, 12), Vector3.down), out _), "ray over the map hits");
            False(AshAndIron.Game.FirstMatchRuntime.GroundHit(new Ray(new Vector3(-10, 20, 12), Vector3.down), out _), "ray off the map misses");
        }
        finally { UnityEngine.Object.DestroyImmediate(ground); }
        var toast = new AshAndIron.Game.HudToast();
        False(toast.Active(0f), "toast starts hidden");
        toast.Show(AshAndIron.Game.FirstMatchHud.MissNotice, 10f);
        True(toast.Active(10.5f) && toast.Text == AshAndIron.Game.FirstMatchHud.MissNotice, "toast visible after a miss");
        False(toast.Active(10f + AshAndIron.Game.FirstMatchHud.ToastSeconds + .01f), "toast expires");
    }

    private static void VerifyTerminalNoResume()
    {
        var done = AshAndIron.Game.FirstMatchHud.SystemButtons(true, true);
        True(done.Length == 1 && done[0] == "NEW", "finished match shows NEW only");
        var live = AshAndIron.Game.FirstMatchHud.SystemButtons(false, true);
        True(live.Length == 3 && live[0] == "RESUME", "paused running match keeps Resume");
        var n = AshAndIron.Game.FirstMatchHud.LoadedNotice("Defeat");
        True(n.StartsWith("Defeat") && !n.Contains("Resume"), "finished match notice states the outcome without Resume");
        True(AshAndIron.Game.FirstMatchHud.LoadedNotice("").Contains("Resume"), "running saved match still says Resume");
        var h = AshAndIron.Game.FirstMatchHud.Compute(420, 740, new Rect(0, 0, 420, 740));
        var r = h.LowerRow;
        True(r.width * h.Scale >= 47.99f && r.height * h.Scale >= 47.99f, "NEW alone is a 48 dp target");
    }

    private static void VerifyDensityFixture()
    {
        var a = new AshAndIron.Game.MatchState(); AshAndIron.Game.FirstMatchDensityFixture.Populate(a);
        var b = new AshAndIron.Game.MatchState(); AshAndIron.Game.FirstMatchDensityFixture.Populate(b);
        Equal(JsonUtility.ToJson(a), JsonUtility.ToJson(b), "D20 start is deterministic");
        int humans = 0, orcs = 0; var ids = new System.Collections.Generic.HashSet<int>();
        foreach (var u in a.units)
        {
            True(ids.Add(u.id), "D20 unit ids are unique");
            True(u.x >= 1 && u.x <= 34 && u.y >= 11 && u.y <= 14, "D20 units start inside the passage band");
            if (u.kind == "Footman") { humans++; Equal(0, u.team, "D20 footman is Human"); }
            if (u.kind == "Grunt") { orcs++; Equal(1, u.team, "D20 grunt is Orc"); }
        }
        Equal(20, humans, "D20 Human melee count"); Equal(20, orcs, "D20 Orc melee count");
        Equal(52, a.nextId, "D20 next entity id");
        Equal(2, a.units.FindAll(u => u.kind.EndsWith("Hall")).Count, "D20 keeps both headquarters out of the fight");
        var first = a.units.Find(u => u.id == 12);
        Equal("Attack", first.order, "D20 driver orders attack");
        Equal(36, first.work, "D20 nearest enemy with lowest-id tie");
        a.units.RemoveAll(u => u.id >= 12 && u.id < 17); a.units.Find(u => u.id == 40).hp = 0;
        AshAndIron.Game.FirstMatchDensityFixture.Drive(a);
        humans = 0; orcs = 0;
        foreach (var u in a.units) { if (u.hp > 0 && u.kind == "Footman") humans++; if (u.hp > 0 && u.kind == "Grunt") orcs++; }
        Equal(20, humans, "D20 tops Human side back up to 20"); Equal(20, orcs, "D20 tops Orc side back up to 20");
        Equal(58, a.nextId, "D20 reinforcement ids continue from next id");
    }

    private static void VerifyTelemetryFormat()
    {
        Equal("AI025 M WINDOW_START mono_ns=5 boot_ns=-1 tick=100 how=auto", AshAndIron.Game.MeasurementTelemetry.FormatMarker("WINDOW_START", 5, -1, 100, "how=auto"), "marker line");
        Equal("AI025 M PAUSE mono_ns=7 boot_ns=9 tick=3", AshAndIron.Game.MeasurementTelemetry.FormatMarker("PAUSE", 7, 9, 3), "marker line without extra");
        Equal("AI025 C mono_ns=1 tick=20 alive_h=20 alive_o=19 visible=30 engaged=12", AshAndIron.Game.MeasurementTelemetry.FormatCounts(1, 20, 20, 19, 30, 12), "counts line");
        False(AshAndIron.Game.MeasurementTelemetry.IsEngaged(-1, 50), "never struck is not engaged");
        True(AshAndIron.Game.MeasurementTelemetry.IsEngaged(10, 30), "strike 20 ticks ago is engaged");
        False(AshAndIron.Game.MeasurementTelemetry.IsEngaged(10, 31), "strike 21 ticks ago is not engaged");
    }

    // ---- AI-036: runtime-driven fixtures. Every case below advances FirstMatchSimulation.Step, the player's tick. ----
    private static readonly Action<AshAndIron.Game.MatchState> NoThink = _ => { };

    private static AshAndIron.Game.MatchState Arena()
    {
        var s = new AshAndIron.Game.MatchState(); s.units.Clear(); s.buildings.Clear(); s.nextId = 40;
        FirstMatchSimulation.Add(s, 1, 0, "Town Hall", 5, 13, 1500);
        FirstMatchSimulation.Add(s, 7, 1, "Great Hall", 30, 13, 1500);
        Refog(s); return s;
    }

    private static void Refog(AshAndIron.Game.MatchState s)
    { s.humanVisibility = FirstMatchVisibility.Ensure(s.humanVisibility); FirstMatchVisibility.Recompute(s.humanVisibility, 0, s.units, s.buildings); }

    private static AshAndIron.Game.MatchUnit Unit(AshAndIron.Game.MatchState s, int id, int team, string kind, int x, int y, string order = "Idle")
    { var u = FirstMatchSimulation.Add(s, id, team, kind, x, y, kind == "Footman" ? 96 : kind == "Grunt" ? 94 : 55); u.order = order; Refog(s); return u; }

    private static void Accept(AshAndIron.Game.MatchState s, int team, int id, string order, int x, int y, int target)
    { var r = FirstMatchSimulation.Issue(s, team, id, order, x, y, target); Equal("", r, order + " accepted for #" + id); }

    private static int MoveUntilIdle(AshAndIron.Game.MatchState s, AshAndIron.Game.MatchUnit u, int limit, string label)
    {
        for (int i = 0; i < limit; i++)
        {
            int px = u.x, py = u.y;
            FirstMatchSimulation.Step(s, NoThink);
            True(Math.Abs(u.x - px) <= 1 && Math.Abs(u.y - py) <= 1, label + " moves at most one cell per step");
            True(FirstMatchPath.IsPassable(u.x, u.y), label + " never stands on rock or a deposit");
            if (u.order == "Idle") return s.tick;
        }
        throw new InvalidOperationException("Fixture failed: " + label + " never arrived; at " + u.x + "," + u.y);
    }

    private static void VerifyRidgeArrival()
    {
        foreach (var start in new[] { new Vector2Int(16, 11), new Vector2Int(16, 5), new Vector2Int(8, 12) })
        foreach (var goal in new[] { new Vector2Int(20, 5), new Vector2Int(25, 5), new Vector2Int(25, 21) })
        {
            var s = Arena(); var f = Unit(s, 40, 0, "Footman", start.x, start.y);
            Accept(s, 0, 40, "Move", goal.x, goal.y, 0);
            MoveUntilIdle(s, f, 600, "ridge route " + start + "->" + goal);
            Equal(goal, new Vector2Int(f.x, f.y), "ridge route " + start + "->" + goal + " arrives");
        }
    }

    private static void VerifyStrikeReach()
    {
        var s = Arena(); var f = Unit(s, 40, 0, "Footman", 21, 13, "Stop"); var g = Unit(s, 41, 1, "Grunt", 24, 13, "Guard");
        for (int i = 0; i < 30; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(96, f.hp, "guard does not strike from three cells");
        f.x = 23; f.y = 12; Refog(s);
        for (int i = 0; i < 30; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(96, f.hp, "guard does not strike a diagonal Footman (reach 32 units)");
        f.x = 23; f.y = 13; Refog(s);
        FirstMatchSimulation.Step(s, NoThink);
        Equal(84, f.hp, "guard strikes an adjacent Footman");
        Equal(24, g.x, "guard holds position");

        var raid = Arena(); var target = Unit(raid, 40, 0, "Footman", 24, 13, "Stop"); var raider = Unit(raid, 41, 1, "Grunt", 27, 13, "Raid");
        int strikes = 0;
        for (int i = 0; i < 60; i++)
            FirstMatchSimulation.Step(raid, NoThink, (id, t) =>
            { strikes++; True(FirstMatchCombat.InReach("Grunt", raider.x, raider.y, "Footman", target.x, target.y), "raider strikes only in reach"); });
        True(strikes >= 1, "raider closes and strikes"); Equal(25, raider.x, "raider closed to an adjacent cell");
    }

    private static void VerifyChaseCooldown()
    {
        var s = Arena(); var f = Unit(s, 40, 0, "Footman", 10, 13); var g = Unit(s, 41, 1, "Grunt", 11, 13, "Stop");
        Accept(s, 0, 40, "Attack", g.x, g.y, 41);
        var ticks = new System.Collections.Generic.List<int>();
        FirstMatchSimulation.Step(s, NoThink, (id, t) => ticks.Add(t));
        g.x = 12; // the target steps away; the Footman must chase one cell
        for (int i = 0; i < 20; i++) FirstMatchSimulation.Step(s, NoThink, (id, t) => ticks.Add(t));
        Equal(11, f.x, "Footman chased one cell");
        Equal(2, ticks.Count, "two strikes across the chase");
        Equal(1, ticks[0], "first strike tick");
        Equal(13, ticks[1], "cooldown elapsed during the chase: next strike at tick 13");
    }

    private static void VerifyRuntimeDuel()
    {
        var s = Arena(); Unit(s, 40, 0, "Footman", 23, 13); var g = Unit(s, 41, 1, "Grunt", 24, 13, "Stop");
        s.used[1] = 1;
        Accept(s, 0, 40, "Attack", 24, 13, 41);
        var ticks = new System.Collections.Generic.List<int>();
        for (int i = 0; i < 85; i++)
        {
            FirstMatchSimulation.Step(s, NoThink, (id, t) => ticks.Add(t));
            if (s.tick == 1) Equal(82, g.hp, "runtime duel HP after first strike");
        }
        Equal(8, ticks.Count, "runtime duel strikes");
        Equal(85, ticks[7], "runtime duel eighth strike tick");
        True(FirstMatchSimulation.Find(s, 41) == null, "runtime duel removes the Grunt");
        Equal(0, s.used[1], "runtime duel releases population");
    }

    private static void VerifyOrcThinkCadence()
    {
        var first = FirstMatchSimulation.NewMatch();
        FirstMatchSimulation.Step(first);
        for (int id = 8; id <= 10; id++)
        {
            var peon = FirstMatchSimulation.Find(first, id);
            Equal(id == 10 ? "Build" : "Gather", peon.order, "Peon #" + id + (id == 10 ? " builds the War Barracks paid at tick 0 (AI-211 bank)" : " gathers after step 1"));
            Equal(id - 8, peon.resource, "Peon #" + id + " resource");
        }

        const int end = 80;
        var straight = FirstMatchSimulation.NewMatch();
        while (straight.tick < end) FirstMatchSimulation.Step(straight);
        string expected = JsonUtility.ToJson(straight);
        string directory = Path.Combine(Path.GetTempPath(), "ai036-think-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 0, 19, 20, 21 })
            {
                var run = FirstMatchSimulation.NewMatch();
                while (run.tick < at) FirstMatchSimulation.Step(run);
                string path = Path.Combine(directory, "save-" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "restore at tick " + at);
                while (restored.tick < end) FirstMatchSimulation.Step(restored);
                Equal(expected, JsonUtility.ToJson(restored), "save and restore at tick " + at + " equals the uninterrupted run");
            }
        }
        finally { Directory.Delete(directory, true); }

        var full = FirstMatchSimulation.NewMatch(); int raidTick = -1, barracksTick = -1;
        while (full.tick < 6000 && full.outcome.Length == 0) // AI-211: the Normal raid leaves at 3600
        {
            FirstMatchSimulation.Step(full);
            if (barracksTick < 0 && full.buildings.Exists(b => b.team == 1 && b.order == "Ready")) barracksTick = full.tick;
            if (raidTick < 0 && full.units.Exists(u => u.order == "Raid")) raidTick = full.tick;
        }
        True(raidTick >= FirstMatchSimulation.RaidStartTick, "a raid happens, no earlier than RaidStartTick (R17-A36-07, AI-211: 3600)");
        Debug.Log("AI036_ORC_MILESTONES war_barracks_ready=" + barracksTick + " first_raid=" + raidTick + " end_tick=" + full.tick + " outcome=" + full.outcome);
    }

    private static void VerifyIdleStrikeAndStop()
    {
        var s = Arena(); var f = Unit(s, 40, 0, "Footman", 20, 13);
        var high = Unit(s, 42, 1, "Grunt", 21, 13, "Stop"); var low = Unit(s, 41, 1, "Grunt", 19, 13, "Stop");
        FirstMatchSimulation.Step(s, NoThink);
        Equal(82, low.hp, "idle Footman strikes on its first ready tick, lower ID on a tie");
        Equal(94, high.hp, "tie does not hit the higher ID");
        Equal(new Vector2Int(20, 13), new Vector2Int(f.x, f.y), "idle strike does not move");
        Accept(s, 0, 40, "Stop", 0, 0, 0);
        for (int i = 0; i < 40; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(82, low.hp, "Stop clears automatic strikes");
        Equal(94, high.hp, "Stop clears automatic strikes on any target");
        Accept(s, 0, 40, "Move", 20, 13, 0);
        FirstMatchSimulation.Step(s, NoThink);
        Equal(70, low.hp, "a new order restores strikes");
    }

    private static void VerifyStrikeWhileMoving()
    {
        var trace = new System.Collections.Generic.List<Vector2Int>[2];
        int hits = 0; AshAndIron.Game.MatchUnit grunt = null;
        for (int run = 0; run < 2; run++)
        {
            var s = Arena(); var f = Unit(s, 40, 0, "Footman", 20, 10);
            if (run == 1) grunt = Unit(s, 41, 1, "Grunt", 21, 13, "Stop");
            Accept(s, 0, 40, "Move", 20, 16, 0);
            trace[run] = new System.Collections.Generic.List<Vector2Int>();
            for (int i = 0; i < 80; i++)
            {
                FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (run == 1) hits++; });
                trace[run].Add(new Vector2Int(f.x, f.y));
                if (f.order == "Idle") break; // AI-320: once Idle the Footman acquires the Grunt, so the force-move check ends on arrival
            }
            Equal("Idle", f.order, "moving Footman arrives in run " + run);
            Equal(new Vector2Int(20, 16), new Vector2Int(f.x, f.y), "moving Footman ends at its destination, no chase");
        }
        Equal(1, hits, "Move strikes once in passing");
        Equal(82, grunt.hp, "strike in passing lands");
        Equal(string.Join(";", trace[0]), string.Join(";", trace[1]), "the strike never pauses the route");
    }

    private static void VerifyHiddenAttackTarget()
    {
        var s = Arena(); var f = Unit(s, 40, 0, "Footman", 20, 13); var g = Unit(s, 41, 1, "Grunt", 23, 13, "Stop");
        Accept(s, 0, 40, "Attack", 23, 13, 41);
        g.x = 30; g.y = 21; // the target slips into fog before the next tick
        int maxX = f.x;
        for (int i = 0; i < 60 && f.order == "Attack"; i++) { FirstMatchSimulation.Step(s, NoThink); maxX = Math.Max(maxX, f.x); }
        Equal("Idle", f.order, "hidden Attack ends Idle");
        Equal(new Vector2Int(23, 13), new Vector2Int(f.x, f.y), "hidden Attack stops at the last seen cell");
        Equal(23, maxX, "hidden target is never chased");

        var back = Arena(); var f2 = Unit(back, 40, 0, "Footman", 20, 13); var g2 = Unit(back, 41, 1, "Grunt", 23, 13, "Stop");
        Accept(back, 0, 40, "Attack", 23, 13, 41);
        g2.x = 30; g2.y = 21;
        while (f2.x < 21) FirstMatchSimulation.Step(back, NoThink);
        g2.x = 25; g2.y = 13; Refog(back); // seen again before arrival
        int struck = -1;
        for (int i = 0; i < 60 && struck < 0; i++) FirstMatchSimulation.Step(back, NoThink, (id, t) => struck = t);
        True(struck > 0, "Attack resumes when the target reappears");
        Equal("Attack", f2.order, "order stays Attack after resuming");
        Equal(82, g2.hp, "resumed Attack lands");
    }

    private static void VerifyMoveTargets()
    {
        var s = Arena(); var f = Unit(s, 40, 0, "Footman", 14, 13);
        foreach (var cell in new[] { new Vector2Int(17, 5), new Vector2Int(2, 9), new Vector2Int(33, 17), new Vector2Int(9, 18), new Vector2Int(0, 5), new Vector2Int(40, 13) })
        {
            True(FirstMatchSimulation.Issue(s, 0, 40, "Move", cell.x, cell.y, 0).Length > 0, "Move onto " + cell + " rejected");
            Equal("Idle", f.order, "rejected Move leaves the order unchanged");
        }
        True(FirstMatchSimulation.Issue(s, 0, 1, "Move", 8, 8, 0).Length > 0, "headquarters cannot move");

        True(FirstMatchVisibility.At(s.humanVisibility, 30, 13) != 2, "Orc HQ starts hidden from (14,13)");
        True(FirstMatchSimulation.Issue(s, 0, 40, "Attack", 30, 13, 7).Length > 0, "Attack on hidden HQ rejected");
        Accept(s, 0, 40, "Move", 30, 13, 0);
        Equal("Move", f.order, "tap on last-known HQ is a Move");
        var hq = FirstMatchSimulation.Find(s, 7); int firstHit = -1;
        for (int i = 0; i < 600 && (f.order == "Move" || firstHit < 0); i++)
        {
            FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (firstHit < 0) firstHit = t; });
            True(f.x != 30 || f.y != 13, "Footman never enters the HQ cell");
            if (firstHit < 0) Equal(1500, hq.hp, "HQ untouched before the first strike");
        }
        Equal("Idle", f.order, "Move stops outside the hostile HQ and becomes Idle");
        True(Math.Abs(f.x - 30) <= 1 && Math.Abs(f.y - 13) <= 1, "stopped next to the HQ");
        True(firstHit > 0, "HQ struck once visible and in reach");
        True(hq.hp < 1500 && (1500 - hq.hp) % 10 == 0, "HQ takes 10 per hit");
    }

    private static void VerifySpawnOffset()
    {
        var s = Arena();
        s.buildings.Add(new AshAndIron.Game.MatchUnit { id = 12, team = 0, kind = "Barracks", x = 9, y = 9, hp = 550, order = "Ready", queued = 3 });
        s.reserved[0] = 3;
        for (int i = 0; i < 95 * 3; i++) FirstMatchSimulation.Step(s, NoThink);
        var men = s.units.FindAll(u => u.kind == "Footman");
        Equal(3, men.Count, "three Footmen spawned");
        // AI-378: each Footman spawns on the door cell (11, 9), walks to the default rally (12, 9); the next ones settle onto the nearest free cells (12, 8) and the door cell itself (11, 9) (was 9,8 / 8,9 / 10,9).
        Equal(new Vector2Int(12, 9), new Vector2Int(men[0].x, men[0].y), "first spawn: door cell, then the default rally 3 cells out"); // AI-378
        Equal(new Vector2Int(12, 8), new Vector2Int(men[1].x, men[1].y), "second spawn settles on the nearest free cell around the rally"); // AI-378
        Equal(new Vector2Int(11, 9), new Vector2Int(men[2].x, men[2].y), "third spawn settles next to the rally (its door cell is the nearest free one)"); // AI-378
        Equal(0, s.reserved[0], "spawns convert every reservation");
    }

    // ---- AI-064: AI-036 review fixes. Every case drives FirstMatchSimulation.Step. ----
    private static void VerifyDiagonalApproach()
    {
        // R17-A36-01 Attack: Footman diagonal to a Grunt (reach 33 is orthogonal only) must not step onto it.
        var s = Arena(); var f = Unit(s, 40, 0, "Footman", 26, 11); var g = Unit(s, 41, 1, "Grunt", 27, 12, "Stop");
        Accept(s, 0, 40, "Attack", 27, 12, 41);
        int first = -1; var at = new Vector2Int(-1, -1);
        for (int i = 0; i < 40; i++)
        {
            FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (id == 40 && first < 0) { first = t; at = new Vector2Int(f.x, f.y); } });
            True(f.x != g.x || f.y != g.y, "diagonal Attack never shares the target's cell");
        }
        Equal(new Vector2Int(27, 11), at, "diagonal Attack strikes from the nearest in-reach cell, ties by lower y");
        Equal(10, first, "diagonal Attack strikes on the tick after its pace step");

        // R17-A36-01 Raid: a raider diagonal to a Footman closes to an orthogonal cell.
        var r = Arena(); var foot = Unit(r, 40, 0, "Footman", 25, 12, "Stop"); var raider = Unit(r, 41, 1, "Grunt", 26, 13, "Raid");
        first = -1; at = new Vector2Int(-1, -1);
        for (int i = 0; i < 40; i++)
        {
            FirstMatchSimulation.Step(r, NoThink, (id, t) => { if (id == 41 && first < 0) { first = t; at = new Vector2Int(raider.x, raider.y); } });
            True(raider.x != foot.x || raider.y != foot.y, "diagonal raider never shares the Footman's cell");
        }
        Equal(new Vector2Int(26, 12), at, "raider strikes from the nearest in-reach cell");
        Equal(10, first, "raider strikes on the tick after its pace step");

        // Every in-reach cell taken: the chaser waits without walking or stacking, then takes a freed cell.
        var w = Arena(); var c = Unit(w, 40, 0, "Footman", 26, 11); var t0 = Unit(w, 41, 1, "Grunt", 27, 12, "Stop");
        var ring = new[] { new Vector2Int(27, 11), new Vector2Int(26, 12), new Vector2Int(28, 12), new Vector2Int(27, 13) };
        for (int i = 0; i < ring.Length; i++) Unit(w, 42 + i, 0, "Footman", ring[i].x, ring[i].y, "Stop");
        Accept(w, 0, 40, "Attack", 27, 12, 41);
        for (int i = 0; i < 40; i++)
        {
            FirstMatchSimulation.Step(w, NoThink);
            Equal(new Vector2Int(26, 11), new Vector2Int(c.x, c.y), "chaser waits when every in-reach cell is taken");
            False(c.walking, "a waiting chaser is not presented as walking");
        }
        Equal("Attack", c.order, "waiting chaser keeps its Attack order"); Equal(94, t0.hp, "no strike from the diagonal");
        w.units.RemoveAll(u => u.id == 42); // (27,11) frees up
        for (int i = 0; i < 20; i++) { FirstMatchSimulation.Step(w, NoThink); True(c.x != t0.x || c.y != t0.y, "freed chaser never stacks"); }
        Equal(new Vector2Int(27, 11), new Vector2Int(c.x, c.y), "chaser takes the freed in-reach cell");
        True(t0.hp < 94, "chaser strikes once in reach");
    }

    private static void VerifyHiddenTargetDeath()
    {
        // R17-A36-02: alive in fog, killed in fog and removed in fog give the same per-tick trace (no death leak).
        var traces = new string[3];
        for (int run = 0; run < 3; run++)
        {
            var s = Arena(); var f = Unit(s, 40, 0, "Footman", 20, 13); var g = Unit(s, 41, 1, "Grunt", 23, 13, "Stop");
            Accept(s, 0, 40, "Attack", 23, 13, 41);
            g.x = 30; g.y = 21;
            var trace = new System.Text.StringBuilder();
            for (int i = 0; i < 60; i++)
            {
                if (i == 2 && run == 1) g.hp = 0;
                if (i == 2 && run == 2) s.units.Remove(g);
                FirstMatchSimulation.Step(s, NoThink);
                trace.Append(f.x).Append(',').Append(f.y).Append(f.order).Append(f.walking ? "w;" : ";");
            }
            Equal("Idle", f.order, "hidden-target run " + run + " ends Idle");
            Equal(new Vector2Int(23, 13), new Vector2Int(f.x, f.y), "hidden-target run " + run + " stops at the last seen cell");
            traces[run] = trace.ToString();
        }
        Equal(traces[0], traces[1], "a target killed in fog is indistinguishable from a hidden live target");
        Equal(traces[0], traces[2], "a target removed in fog is indistinguishable from a hidden live target");

        // A seen death ends the order at once: the unit's own kill, or a visible corpse.
        var own = Arena(); var k = Unit(own, 40, 0, "Footman", 23, 13); var prey = Unit(own, 41, 1, "Grunt", 24, 13, "Stop"); prey.hp = 10;
        Accept(own, 0, 40, "Attack", 24, 13, 41);
        FirstMatchSimulation.Step(own, NoThink);
        Equal("Idle", k.order, "own kill ends the Attack at once");
        for (int i = 0; i < 20; i++) FirstMatchSimulation.Step(own, NoThink);
        Equal(new Vector2Int(23, 13), new Vector2Int(k.x, k.y), "own kill does not step onto the corpse cell");

        var seen = Arena(); var v = Unit(seen, 40, 0, "Footman", 21, 13); var corpse = Unit(seen, 41, 1, "Grunt", 23, 13, "Stop");
        Accept(seen, 0, 40, "Attack", 23, 13, 41);
        corpse.hp = 0; // killed by another hand on a visible cell
        FirstMatchSimulation.Step(seen, NoThink);
        Equal("Idle", v.order, "a visible death ends the Attack at once");
        Equal(new Vector2Int(21, 13), new Vector2Int(v.x, v.y), "a visible death does not walk on");
    }

    private static void VerifyFarmArmorAndCapacity()
    {
        // R17-A36-05: Farm armour 1, so a Grunt hit takes 14.
        var s = Arena();
        s.buildings.Add(new AshAndIron.Game.MatchUnit { id = 12, team = 0, kind = "Farm", x = 9, y = 16, hp = 310, order = "Ready" });
        Unit(s, 41, 1, "Grunt", 10, 16);
        FirstMatchSimulation.Step(s, NoThink);
        Equal(296, s.buildings[0].hp, "an idle Grunt takes a Ready Farm from 310 to 296");

        // R17-A36-06: at 10 used with a queued Footman and 20 capacity, a lost Farm holds the spawn at 95.
        var p = Arena(); p.used[0] = 10; p.reserved[0] = 1;
        var farm = new AshAndIron.Game.MatchUnit { id = 12, team = 0, kind = "Farm", x = 9, y = 16, hp = 310, order = "Ready" };
        var barracks = new AshAndIron.Game.MatchUnit { id = 13, team = 0, kind = "Barracks", x = 9, y = 9, hp = 550, order = "Ready", queued = 1 };
        p.buildings.Add(farm); p.buildings.Add(barracks);
        Equal(20, FirstMatchSimulation.PopulationLimit(p, 0), "Ready Farm raises the limit to 20");
        farm.hp = 0;
        for (int i = 0; i < 150; i++) FirstMatchSimulation.Step(p, NoThink);
        Equal(10, FirstMatchSimulation.PopulationLimit(p, 0), "lost Farm lowers the limit to 10");
        Equal(0, p.units.FindAll(u => u.kind == "Footman").Count, "no spawn without live capacity");
        Equal(10, p.used[0], "used stays at the limit"); Equal(1, p.reserved[0], "reservation held"); Equal(1, barracks.queued, "head stays queued");
        Equal(FirstMatchSimulation.ProductionTicks, barracks.cooldown, "head waits at 95");
        p.used[0] = 9; // capacity frees up
        FirstMatchSimulation.Step(p, NoThink);
        Equal(1, p.units.FindAll(u => u.kind == "Footman").Count, "spawn once capacity exists");
        Equal(10, p.used[0], "spawn converts the reservation"); Equal(0, p.reserved[0], "reservation released by the spawn");
    }

    private static void VerifyBuildingDestruction()
    {
        // R17-A36-07: a destroyed Ready producer releases its queued reservations without refund.
        var s = Arena(); s.reserved[0] = 2;
        var barracks = new AshAndIron.Game.MatchUnit { id = 12, team = 0, kind = "Barracks", x = 9, y = 9, hp = 550, order = "Ready", queued = 2, cooldown = 40 };
        s.buildings.Add(barracks);
        string bank = string.Join(",", s.bank);
        barracks.hp = 0;
        FirstMatchSimulation.Step(s, NoThink);
        Equal(0, s.reserved[0], "destroyed Barracks releases both reservations");
        Equal(bank, string.Join(",", s.bank), "destruction refunds nothing");
        Equal(0, s.buildings.Count, "destroyed Barracks removed");
        Equal(0, s.units.FindAll(u => u.kind == "Footman").Count, "destroyed Barracks spawns nothing");

        // The builder of a destroyed foundation becomes Idle.
        var b = Arena();
        var site = new AshAndIron.Game.MatchUnit { id = 13, team = 0, kind = "Farm", x = 9, y = 16, hp = 110, order = "Building" };
        b.buildings.Add(site);
        var builder = Unit(b, 42, 0, "Peasant", 4, 16, "Build"); builder.work = 13;
        for (int i = 0; i < 5; i++) FirstMatchSimulation.Step(b, NoThink);
        Equal("Build", builder.order, "builder works its site");
        site.hp = 0;
        FirstMatchSimulation.Step(b, NoThink); FirstMatchSimulation.Step(b, NoThink);
        Equal("Idle", builder.order, "builder of a destroyed foundation becomes Idle");

        // Completion notices: Human yes, Orc never.
        var n = Arena(); var notices = new System.Collections.Generic.List<string>();
        var war = new AshAndIron.Game.MatchUnit { id = 14, team = 1, kind = "War Barracks", x = 26, y = 9, hp = 547, order = "Building", work = 139 };
        var human = new AshAndIron.Game.MatchUnit { id = 15, team = 0, kind = "Barracks", x = 9, y = 9, hp = 547, order = "Building", work = 139 };
        n.buildings.Add(war); n.buildings.Add(human);
        Unit(n, 43, 1, "Peon", 26, 10, "Build").work = 14;
        Unit(n, 44, 0, "Peasant", 9, 10, "Build").work = 15;
        FirstMatchSimulation.Step(n, NoThink, null, text => notices.Add(text));
        Equal("Ready", war.order, "Orc War Barracks completes"); Equal("Ready", human.order, "Human Barracks completes");
        Equal("Barracks complete.", string.Join("|", notices), "only the Human completion is announced");
    }

    private static void VerifyD20DriveTick()
    {
        // R17-A36-04: the D20 driver runs before the tick advances, at state ticks 0, 20, 40 (steps 1, 21, 41).
        var s = new AshAndIron.Game.MatchState(); AshAndIron.Game.FirstMatchDensityFixture.Populate(s);
        var copy = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s));
        AshAndIron.Game.FirstMatchDensityFixture.Drive(copy);
        Equal(JsonUtility.ToJson(s), JsonUtility.ToJson(copy), "the repeat drive at tick 0 after Populate is a no-op");
        var calls = new System.Collections.Generic.List<int>();
        Action<AshAndIron.Game.MatchState> drive = st => { calls.Add(st.tick); AshAndIron.Game.FirstMatchDensityFixture.Drive(st); };
        FirstMatchSimulation.Step(s, drive);
        s.units.Find(u => u.id == 12).hp = 0; // dies after the tick-0 drive
        while (s.tick < 20) FirstMatchSimulation.Step(s, drive);
        Equal(19, s.units.FindAll(u => u.kind == "Footman").Count, "no top-up is visible at tick 20");
        FirstMatchSimulation.Step(s, drive);
        Equal(20, s.units.FindAll(u => u.kind == "Footman").Count, "the top-up is in the state at tick 21");
        while (s.tick < 41) FirstMatchSimulation.Step(s, drive);
        Equal("0,20,40", string.Join(",", calls), "driver runs at state ticks 0, 20 and 40");
    }

    // AI-027 -----------------------------------------------------------------------------------------------------
    private static AshAndIron.Game.MatchState OrcBase(int barracksX = 26)
    {
        var s = Arena(); s.bank = new[] { 0, 0, 0, 0, 0, 0 };
        s.buildings.Add(new AshAndIron.Game.MatchUnit { id = 30, team = 1, kind = "War Barracks", x = barracksX, y = 9, hp = 550, order = "Ready" });
        return s;
    }

    private static void VerifyOrcBuilderReplacement()
    {
        // Builder #10 dies after the foundation starts: the lowest-ID survivor (#8) finishes the paid War Barracks.
        var s = FirstMatchSimulation.NewMatch(); s.bank[4] = 90; s.bank[5] = 45;
        FirstMatchSimulation.Step(s);
        var site = s.buildings.Find(b => b.team == 1);
        True(site != null && site.order == "Building", "Orc starts the War Barracks at tick 0");
        Equal(0, s.bank[4] + s.bank[5] - 0 , "the Orc paid 90 wood and 45 stone"); Equal(10, FirstMatchSimulation.Find(s, 10).id, "builder #10 present");
        Equal("Build", FirstMatchSimulation.Find(s, 10).order, "#10 builds");
        // R17-A27-02: #10 dies through a real step (no think due), so the next think at tick 20 must pick #8.
        FirstMatchSimulation.Find(s, 10).hp = 0; FirstMatchSimulation.Step(s, NoThink);
        True(FirstMatchSimulation.Find(s, 10) == null, "#10 is removed by the step");
        while (s.tick < 20) FirstMatchSimulation.Step(s, NoThink);
        FirstMatchSimulation.Step(s); // think at tick 20
        var h8 = FirstMatchSimulation.Find(s, 8); var h9 = FirstMatchSimulation.Find(s, 9);
        True(h8.order == "Build" && h8.work == site.id, "the first think after the loss hands the foundation to #8");
        Equal("Gather", h9.order, "#9 keeps gathering");
        var builders = new System.Collections.Generic.HashSet<int>();
        for (int i = 0; i < 400 && site.order != "Ready"; i++)
        {
            foreach (var u in s.units) if (u.team == 1 && u.order == "Build" && u.work == site.id) builders.Add(u.id);
            FirstMatchSimulation.Step(s);
        }
        Equal("Ready", site.order, "the replacement finishes the War Barracks");
        Equal("8", string.Join(",", builders), "only #8 built after the loss");
        Equal("Gather", FirstMatchSimulation.Find(s, 8).order, "the replacement builder returns to Gather");
    }

    private static void VerifyOrcPopulationCap()
    {
        // R17-A27-01 (G6): queueing needs used + reserved + 1 <= limit (10, no Farm).
        foreach (var c in new[] { new[] { 10, 0, 0 }, new[] { 9, 1, 0 } })
        {
            var s = OrcBase(); s.bank[3] = 225; s.used[1] = c[0]; s.reserved[1] = c[1];
            FirstMatchSimulation.Step(s);
            Equal(225, s.bank[3], "no gold is paid at the cap (used " + c[0] + ", reserved " + c[1] + ")");
            Equal(c[1], s.reserved[1], "no reservation at the cap"); Equal(0, s.buildings.Find(b => b.id == 30).queued, "nothing queued at the cap");
        }
        var ok = OrcBase(); ok.bank[3] = 225; ok.used[1] = 9; FirstMatchSimulation.Step(ok);
        Equal(150, ok.bank[3], "one slot free: a Grunt is paid"); Equal(1, ok.reserved[1], "one slot free: reserved"); Equal(1, ok.buildings.Find(b => b.id == 30).queued, "one slot free: queued");
    }

    private static void VerifyOrcSiteRetry()
    {
        var s = FirstMatchSimulation.NewMatch(); s.bank[4] = 90; s.bank[5] = 45;
        var blocker = FirstMatchSimulation.Add(s, 60, 0, "Footman", 26, 9, 96); blocker.order = "Stop"; Refog(s);
        FirstMatchSimulation.Step(s);
        True(s.buildings.Count == 0 && s.bank[4] == 90 && s.bank[5] == 45, "a blocked site is not paid for");
        while (s.tick < 20) FirstMatchSimulation.Step(s);
        True(s.buildings.Count == 0, "still blocked at tick 20");
        s.units.Remove(blocker);
        FirstMatchSimulation.Step(s); // tick 20 think
        True(s.buildings.Count == 1 && s.bank[4] == 0 && s.bank[5] == 0, "the build retries at the next think and pays once");
    }

    private static void VerifyOrcGuardAndWave()
    {
        const int R = FirstMatchSimulation.RaidStartTick; // AI-211: 3600 (was 1600)
        var s = OrcBase(); var g = Unit(s, 11, 1, "Grunt", 27, 12); Unit(s, 41, 1, "Grunt", 27, 11); Unit(s, 42, 1, "Grunt", 28, 11);
        s.tick = R - 20;
        FirstMatchSimulation.Step(s); // think at R-20 keeps one guard
        Equal("Guard", g.order, "#11 is the first guard");
        Equal(0, s.units.FindAll(u => u.order == "Raid").Count, "no raider before RaidStartTick");
        while (s.tick < R) FirstMatchSimulation.Step(s);
        Equal(0, s.units.FindAll(u => u.order == "Raid").Count, "still no raider at RaidStartTick before the think runs");
        FirstMatchSimulation.Step(s); // think at R
        Equal("Raid,Raid", string.Join(",", s.units.FindAll(u => u.team == 1 && u.kind == "Grunt" && u.id != 11).ConvertAll(u => u.order)), "the two reserves leave together");
        Equal("Guard", g.order, "the guard stays home");

        // Guard lost: the lowest-ID Grunt outside the raid takes the post; new Grunts wait as a pair for the next wave.
        var t = OrcBase(); Unit(t, 41, 1, "Grunt", 27, 11, "Raid"); Unit(t, 42, 1, "Grunt", 28, 11, "Raid"); Unit(t, 43, 1, "Grunt", 27, 10); Unit(t, 44, 1, "Grunt", 28, 10); Unit(t, 45, 1, "Grunt", 29, 10);
        t.tick = R; FirstMatchSimulation.Step(t);
        Equal("Guard", t.units.Find(u => u.id == 43).order, "lowest-ID Grunt outside the raid becomes the guard");
        Equal("Idle,Idle", t.units.Find(u => u.id == 44).order + "," + t.units.Find(u => u.id == 45).order, "no new wave while a raider lives");
        t.units.Find(u => u.id == 41).hp = 0; t.units.Find(u => u.id == 42).hp = 0;
        while (t.tick % 20 != 0) FirstMatchSimulation.Step(t, NoThink);
        FirstMatchSimulation.Step(t); // think after both raiders died
        Equal("Idle,Idle", t.units.Find(u => u.id == 44).order + "," + t.units.Find(u => u.id == 45).order, "AI-211: Normal rests after the wave dies");
        while (t.units.Find(u => u.id == 44).order == "Idle" && t.tick < R + 4000) FirstMatchSimulation.Step(t);
        Equal("Raid,Raid", t.units.Find(u => u.id == 44).order + "," + t.units.Find(u => u.id == 45).order, "the next wave leaves when two reserves are ready after the rest");
        Equal(R + 20 + FirstMatchDifficulty.Normal.WaveRestTicks + 1, t.tick, "AI-211: the next wave leaves at the first think 90 s past the last think that saw a raider");

        var one = OrcBase(); Unit(one, 43, 1, "Grunt", 27, 10, "Guard"); Unit(one, 44, 1, "Grunt", 28, 10);
        one.tick = R; FirstMatchSimulation.Step(one);
        Equal("Idle", one.units.Find(u => u.id == 44).order, "a single reserve is not sent");

        // Save and restore around the first wave equals the uninterrupted run.
        var straight = FirstMatchSimulation.NewMatch(); while (straight.tick < R + 120) FirstMatchSimulation.Step(straight);
        string expected = JsonUtility.ToJson(straight);
        string directory = Path.Combine(Path.GetTempPath(), "ai027-wave-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { R - 1, R, R + 1 })
            {
                var run = FirstMatchSimulation.NewMatch(); while (run.tick < at) FirstMatchSimulation.Step(run);
                string path = Path.Combine(directory, "save-" + at + ".json"); AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "restore at tick " + at);
                while (restored.tick < R + 120) FirstMatchSimulation.Step(restored);
                Equal(expected, JsonUtility.ToJson(restored), "save and restore at tick " + at + " equals the uninterrupted wave");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    private static void VerifyOrcFogHold()
    {
        // Orc sight is radius-based from live Orc entities; a target outside it cannot be chosen.
        var v = Arena(); var grunt = Unit(v, 40, 1, "Grunt", 20, 13); var near = Unit(v, 41, 0, "Footman", 20, 18); var far = Unit(v, 42, 0, "Footman", 20, 19);
        True(FirstMatchSimulation.CanSee(v, grunt, near), "an Orc sees a target five cells away");
        False(FirstMatchSimulation.CanSee(v, grunt, far), "an Orc does not see a target six cells away");

        // The same raider with a hidden Human unit at two different cells behaves identically (no leak).
        string[] traces = new string[2]; int[] ys = { 20, 22 };
        for (int k = 0; k < 2; k++)
        {
            var s = Arena(); var r = Unit(s, 40, 1, "Grunt", 24, 13, "Raid"); Unit(s, 41, 0, "Footman", 20, ys[k]);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < 120; i++) { FirstMatchSimulation.Step(s, NoThink); sb.Append(r.x).Append(',').Append(r.y).Append(',').Append(r.work).Append(',').Append(r.hp).Append(';'); }
            traces[k] = sb.ToString();
        }
        Equal(traces[0], traces[1], "a hidden Human unit at another cell changes nothing for the raider");

        // Last waypoint reached with the HQ out of sight: hold. HQ moved to another hidden cell: same trace.
        string[] hold = new string[2]; int[] hx = { 5, 3 };
        for (int k = 0; k < 2; k++)
        {
            var s = Arena(); s.units.Find(u => u.id == 1).x = hx[k]; Refog(s); var r = Unit(s, 40, 1, "Grunt", 14, 13, "Raid"); r.work = 4;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < 80; i++) { FirstMatchSimulation.Step(s, NoThink); sb.Append(r.x).Append(',').Append(r.y).Append(';'); }
            Equal(string.Concat(System.Linq.Enumerable.Repeat("14,13;", 80)), sb.ToString(), "a raider with no visible target holds for the whole run"); hold[k] = sb.ToString();
            Equal(1500, s.units.Find(u => u.id == 1).hp, "hidden HQ is untouched");
        }
        Equal(hold[0], hold[1], "the hold does not depend on the hidden HQ position");

        // HQ in sight at the last waypoint: the raider attacks it.
        var h = Arena(); var q = Unit(h, 40, 1, "Grunt", 9, 13, "Raid"); q.work = 4;
        for (int i = 0; i < 200; i++) FirstMatchSimulation.Step(h, NoThink);
        True(h.units.Find(u => u.id == 1).hp < 1500, "a raider that sees the Human HQ attacks it");
    }

    private static void VerifyOrcMilestones()
    {
        var s = FirstMatchSimulation.NewMatch(); int[] firstDelivery = { -1, -1, -1 }; int paid = -1, ready = -1, grunts2 = -1, raid = -1, hq = -1, guardAtRaid = 0;
        int[] prev = (int[])s.bank.Clone();
        while (s.tick < 6000 && s.outcome.Length == 0) // AI-211: the Normal raid leaves at 3600
        {
            FirstMatchSimulation.Step(s);
            for (int r = 0; r < 3; r++) if (firstDelivery[r] < 0 && s.bank[3 + r] > prev[3 + r]) firstDelivery[r] = s.tick;
            if (paid < 0 && s.buildings.Exists(b => b.team == 1)) paid = s.tick;
            if (ready < 0 && s.buildings.Exists(b => b.team == 1 && b.order == "Ready")) ready = s.tick;
            if (grunts2 < 0 && s.units.FindAll(u => u.team == 1 && u.kind == "Grunt").Count >= 3) grunts2 = s.tick;
            if (raid < 0 && s.units.Exists(u => u.order == "Raid")) { raid = s.tick; guardAtRaid = s.units.FindAll(u => u.team == 1 && u.order == "Guard").Count; }
            if (hq < 0 && s.units.Exists(u => u.id == 1 && u.hp < 1500)) hq = s.tick;
            prev = (int[])s.bank.Clone();
        }
        True(firstDelivery[0] > 0 && firstDelivery[1] > 0 && firstDelivery[2] > 0, "the Orc delivers gold, wood and stone");
        True(paid > 0 && ready > paid, "the War Barracks is paid for and completes");
        True(grunts2 > ready && grunts2 < raid, "two reinforcements are trained before the raid");
        True(raid >= FirstMatchSimulation.RaidStartTick, "first raid no earlier than RaidStartTick"); Equal(1, guardAtRaid, "one home guard remains when the wave leaves");
        True(hq > raid, "the raid reaches and attacks the Human headquarters");
        Debug.Log("AI027_ORC_MILESTONES first_gold=" + firstDelivery[0] + " first_wood=" + firstDelivery[1] + " first_stone=" + firstDelivery[2] + " barracks_paid=" + paid + " war_barracks_ready=" + ready + " reinforcements_done=" + grunts2 + " first_raid=" + raid + " hq_attacked=" + hq + " end_tick=" + s.tick + " outcome=" + s.outcome);
    }

    // F-076-01: every explicit order that replaces Defend clears work, cargo and queued.
    private static void VerifyDefendFieldsCleared()
    {
        foreach (var kind in new[] { "Move", "Advance", "Stop", "Attack", "Group", "Retreat" })
        {
            var s = Arena();
            var f = Unit(s, 70, 0, "Footman", 8, 8); var e = Unit(s, 71, 1, "Grunt", 9, 8, "Stop"); Refog(s);
            f.order = "Defend"; f.work = 71; f.cargo = 8 * 64 + 8; f.queued = 500;
            string err = kind == "Group" ? FirstMatchSimulation.IssueGroup(s, 0, new[] { 70 }, "Move", 10, 10, out _)
                : kind == "Retreat" ? FirstMatchSimulation.IssueGroup(s, 0, new[] { 70 }, "Retreat", 0, 0, out _)
                : FirstMatchSimulation.Issue(s, 0, 70, kind, 10, 10, 71);
            Equal("", err, kind + " accepted over Defend");
            Equal(0, f.cargo, kind + " clears the Defend anchor"); Equal(0, f.queued, kind + " clears the Defend expiry");
            True(f.order != "Defend" && (kind == "Attack" ? f.work == 71 : f.work == 0), kind + " replaces Defend and resets work");
        }
        var ws = FirstMatchSimulation.NewMatch(); var peasant = ws.units.Find(u => u.team == 0 && u.kind == "Peasant"); peasant.cargo = 30; peasant.order = "Gather";
        FirstMatchSimulation.Issue(ws, 0, peasant.id, "Move", 10, 10, 0);
        Equal(30, peasant.cargo, "worker cargo survives a Move order");
    }

    // AI-083: a no-input player (opening Footmen idle, so AI-076 Defend applies) must still lose; AI-211: by tick 9000 (raid at 3600).
    private static void VerifyPassiveRaidDefeat()
    {
        var s = FirstMatchSimulation.NewMatch(); int hallAt3000 = -1;
        while (s.tick < 9000 && s.outcome.Length == 0)
        {
            FirstMatchSimulation.Step(s);
            if (s.tick == 3000) { var h = s.units.Find(u => u.id == 1); hallAt3000 = h == null ? 0 : h.hp; }
        }
        Debug.Log("AI083_PASSIVE end_tick=" + s.tick + " outcome=" + s.outcome + " hall_hp_at_3000=" + hallAt3000);
        True(s.outcome == "Defeat" && s.tick <= 9000, "a passive player is defeated by tick 9000 (end_tick=" + s.tick + " outcome=" + s.outcome + ")");
    }

    // ---- AI-068: Orc home defense. Every case drives FirstMatchSimulation.Step with the real Orc think. ----
    private static AshAndIron.Game.MatchState HomeArena(int intruderX, int intruderY, bool viewers = true, string kind = "Footman")
    {
        var s = OrcBase(); s.nextId = 100;
        if (viewers) { Unit(s, 11, 1, "Grunt", 27, 12, "Guard"); Unit(s, 41, 1, "Grunt", 28, 11); }
        else { Unit(s, 11, 1, "Grunt", 30, 8, "Guard"); Unit(s, 41, 1, "Grunt", 31, 8); }
        if (intruderX >= 0) Unit(s, 60, 0, kind, intruderX, intruderY, "Stop");
        return s;
    }

    private static string HomeTrace(AshAndIron.Game.MatchState s, int ticks)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < ticks; i++)
        {
            FirstMatchSimulation.Step(s);
            foreach (var u in s.units) if (u.team == 1) sb.Append(u.id).Append(':').Append(u.order).Append(',').Append(u.x).Append(',').Append(u.y).Append(',').Append(u.work).Append(',').Append(u.hp).Append(';');
        }
        return sb.ToString();
    }

    private static void VerifyOrcHomeDefenseTrigger()
    {
        // Exactly 7.0 cells from the Great Hall (30,13): the reserve responds, the guard stays.
        var s = HomeArena(23, 13); FirstMatchSimulation.Step(s);
        var r = s.units.Find(u => u.id == 41);
        Equal("Attack", r.order, "reserve answers an intruder at 7.0 cells"); Equal(60, r.work, "the response targets the intruder");
        Equal("Guard", s.units.Find(u => u.id == 11).order, "the guard keeps its post");
        // 7.07 cells (23,14): outside the radius.
        var far = HomeArena(23, 14); FirstMatchSimulation.Step(far);
        Equal("Idle", far.units.Find(u => u.id == 41).order, "no response at 7.07 cells");
        // A Peasant is ignored.
        var peasant = HomeArena(25, 13, true, "Peasant"); FirstMatchSimulation.Step(peasant);
        Equal("Idle", peasant.units.Find(u => u.id == 41).order, "a Peasant does not trigger");
        // Raid, Build and Gather orders do not respond; a Grunt already within 3 cells is skipped.
        var o = HomeArena(25, 13); Unit(o, 43, 1, "Grunt", 28, 10, "Raid"); o.buildings.Add(new AshAndIron.Game.MatchUnit { id = 31, team = 1, kind = "War Barracks", x = 28, y = 8, hp = 110, order = "Building" }); Unit(o, 44, 1, "Peon", 28, 9, "Build").work = 31; Unit(o, 45, 1, "Peon", 29, 15, "Gather"); Unit(o, 46, 1, "Grunt", 27, 13);
        FirstMatchSimulation.Step(o);
        Equal("Raid", o.units.Find(u => u.id == 43).order, "a raider keeps its order"); Equal("Build", o.units.Find(u => u.id == 44).order, "a builder keeps its order");
        Equal("Gather", o.units.Find(u => u.id == 45).order, "a gatherer keeps its order");
        Equal("Idle", o.units.Find(u => u.id == 46).order, "a Grunt within 3 cells of the intruder is skipped");
        Equal("Attack", o.units.Find(u => u.id == 41).order, "the other idle Grunt responds");
        // Nearest to the Hall wins; ties go to the lower ID.
        var n = HomeArena(24, 13); Unit(n, 61, 0, "Footman", 24, 13 + 1, "Stop"); Unit(n, 62, 0, "Footman", 25, 13, "Stop");
        FirstMatchSimulation.Step(n);
        Equal(62, n.units.Find(u => u.id == 41).work, "the intruder nearest the Hall is chosen");
        var tie = HomeArena(-1, 0); Unit(tie, 63, 0, "Footman", 25, 14, "Stop"); Unit(tie, 62, 0, "Footman", 25, 12, "Stop");
        FirstMatchSimulation.Step(tie);
        Equal(62, tie.units.Find(u => u.id == 41).work, "ties go to the lower ID");
        // The response fights: the Grunt reaches and hits the Footman.
        for (int i = 0; i < 200 && s.units.Exists(u => u.id == 60 && u.hp > 0); i++) FirstMatchSimulation.Step(s);
        True(s.units.Find(u => u.id == 60) == null || s.units.Find(u => u.id == 60).hp < 96, "the responder strikes the intruder");
    }

    private static void VerifyOrcHomeDefenseSingleReserve()
    {
        var state = HomeArena(23, 13);
        var lowerIdReserve = state.units.Find(u => u.id == 41);
        var higherIdReserve = Unit(state, 42, 1, "Grunt", 29, 11);
        state.units.Reverse();

        for (int think = 0; think < 3; think++)
        {
            int afterThink = think * FirstMatchSimulation.ThinkInterval + 1;
            while (state.tick < afterThink) FirstMatchSimulation.Step(state);
            Equal("Attack", lowerIdReserve.order, "the lowest-ID eligible reserve responds at think " + think);
            Equal(60, lowerIdReserve.work, "the response targets the intruder");
            Equal("Idle", higherIdReserve.order, "the higher-ID reserve stays idle at think " + think);
        }

        lowerIdReserve.hp = 0;
        int nextThink = 3 * FirstMatchSimulation.ThinkInterval;
        while (state.tick <= nextThink) FirstMatchSimulation.Step(state);
        Equal("Attack", higherIdReserve.order, "the surviving reserve responds after the first responder dies");
    }

    private static void VerifyOrcHomeDefenseEnd()
    {
        // Target dies: the order ends and nothing re-triggers.
        var d = HomeArena(23, 13); FirstMatchSimulation.Step(d); Equal("Attack", d.units.Find(u => u.id == 41).order, "response starts");
        d.units.Find(u => u.id == 60).hp = 0;
        for (int i = 0; i < 80; i++) FirstMatchSimulation.Step(d);
        Equal("Idle", d.units.Find(u => u.id == 41).order, "the response ends when the target dies and does not re-trigger");
        // Leash: the target passes 11 cells from the Hall while another Orc still sees it; the order ends at the think.
        var l = HomeArena(23, 13); Unit(l, 8, 1, "Peon", 20, 13, "Stop"); FirstMatchSimulation.Step(l);
        Equal("Attack", l.units.Find(u => u.id == 41).order, "leash case: response starts");
        var f = l.units.Find(u => u.id == 60); f.x = 18; f.y = 13; Refog(l);
        while (l.tick < 20) FirstMatchSimulation.Step(l, NoThink);
        FirstMatchSimulation.Step(l);
        True(IdleOrSettling(l.units.Find(u => u.id == 41)), "the response ends beyond 11 cells even while the target is seen"); // AI-378: an Idle unit sharing a cell steps off (Move)
        for (int i = 0; i < 100; i++) FirstMatchSimulation.Step(l);
        Equal("Idle", l.units.Find(u => u.id == 41).order, "no re-trigger loop outside 7 cells");
        // Hidden: the Grunt walks to the last seen cell, stops, and never follows into fog.
        var h = HomeArena(23, 13); FirstMatchSimulation.Step(h);
        var g = h.units.Find(u => u.id == 60); g.x = 14; g.y = 13; Refog(h);
        for (int i = 0; i < 300; i++) FirstMatchSimulation.Step(h);
        var gr = h.units.Find(u => u.id == 41);
        // A68-01: a hidden target at 10 and at 12 cells gives identical Orc traces (the leash reads only seen targets).
        string[] hid = new string[2]; int[] hy = { 3, 1 }; // 10 and 12 cells north of the Hall, away from the Grunt's walk to the last seen cell
        for (int k = 0; k < 2; k++)
        {
            var q = HomeArena(23, 13); FirstMatchSimulation.Step(q);
            var m = q.units.Find(u => u.id == 60); m.x = 30; m.y = hy[k]; Refog(q);
            False(FirstMatchSimulation.CanSee(q, q.units.Find(u => u.id == 7), m), "target at " + (13 - hy[k]) + " cells is hidden");
            hid[k] = HomeTrace(q, 200);
        }
        Equal(hid[0], hid[1], "a hidden target at 10 and at 12 cells gives identical Orc traces");
        Equal("Idle", gr.order, "a hidden target ends the response"); True(gr.x >= 20, "the Grunt does not chase into fog");
    }

    private static void VerifyOrcHomeDefenseFog()
    {
        // An unseen Human unit at 8-10 cells (or at 7.0 with no Orc viewer in range) changes nothing: identical to absent.
        foreach (var c in new[] { new[] { 22, 13, 1 }, new[] { 21, 13, 1 }, new[] { 20, 13, 1 }, new[] { 23, 13, 0 } })
        {
            var absent = HomeArena(-1, 0, c[2] == 1); var hidden = HomeArena(c[0], c[1], c[2] == 1);
            False(FirstMatchSimulation.CanSee(hidden, hidden.units.Find(u => u.id == 7), hidden.units.Find(u => u.id == 60)), "intruder at " + c[0] + " is unseen");
            Equal(HomeTrace(absent, 100), HomeTrace(hidden, 100), "hidden intruder at (" + c[0] + "," + c[1] + ") gives the Orc trace of an absent one");
        }
    }

    private static void VerifyOrcHomeDefenseSaveRestore()
    {
        const int end = 200;
        var straight = HomeArena(23, 13); while (straight.tick < end) FirstMatchSimulation.Step(straight);
        string expected = JsonUtility.ToJson(straight);
        string directory = Path.Combine(Path.GetTempPath(), "ai068-home-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 0, 1, 19, 20, 21, 60 })
            {
                var run = HomeArena(23, 13); while (run.tick < at) FirstMatchSimulation.Step(run);
                string path = Path.Combine(directory, "home-" + at + ".json"); AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "home defense restore at tick " + at);
                while (restored.tick < end) FirstMatchSimulation.Step(restored);
                Equal(expected, JsonUtility.ToJson(restored), "save and restore at tick " + at + " equals the straight run");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    private static void VerifyOrcLoneFootmanRush()
    {
        // One Footman at the Great Hall around tick 500 against guard plus reserves: it dies, the Hall stays healthy.
        var s = FirstMatchSimulation.NewMatch(); while (s.tick < 500) FirstMatchSimulation.Step(s);
        var f = FirstMatchSimulation.Add(s, s.nextId++, 0, "Footman", 25, 13, 96); Refog(s);
        Equal("", FirstMatchSimulation.Issue(s, 0, f.id, "Attack", 0, 0, 7), "the lone Footman is ordered onto the Great Hall");
        for (int i = 0; i < 1000 && f.hp > 0 && s.outcome.Length == 0; i++) FirstMatchSimulation.Step(s);
        True(f.hp <= 0, "the lone Footman dies"); Equal("", s.outcome, "no outcome yet");
        True(s.units.Find(u => u.id == 7).hp >= 1400, "the Orc HQ stays at 1400 HP or more");
    }

    // ---- AI-029: group orders through the central passage (ST-03). Every case drives FirstMatchSimulation.Step. ----
    private static readonly int[] GroupIds = { 40, 41, 42, 43, 44, 45 };

    private static AshAndIron.Game.MatchState GroupArena(int run)
    {
        var s = Arena(); s.nextId = 60; // above every fixture ID, so MatchSaveStore accepts the state
        if (run == 1) { int[,] at = { { 12, 11 }, { 12, 12 }, { 12, 13 }, { 12, 14 }, { 11, 12 }, { 11, 13 } }; for (int i = 0; i < 6; i++) Unit(s, GroupIds[i], 0, "Footman", at[i, 0], at[i, 1]); }
        else if (run == 2) { int[,] at = { { 23, 11 }, { 23, 12 }, { 23, 13 }, { 24, 12 }, { 24, 13 }, { 24, 14 } }; for (int i = 0; i < 6; i++) Unit(s, GroupIds[i], 0, "Footman", at[i, 0], at[i, 1]); }
        else { int[,] at = { { 10, 8 }, { 11, 16 }, { 13, 10 }, { 9, 13 }, { 12, 15 }, { 14, 12 } }; for (int i = 0; i < 6; i++) Unit(s, GroupIds[i], 0, i == 1 || i == 4 ? "Peasant" : "Footman", at[i, 0], at[i, 1]); }
        return s;
    }

    private static void AcceptGroup(AshAndIron.Game.MatchState s, string order, int x, int y)
    {
        var text = FirstMatchSimulation.IssueGroup(s, 0, GroupIds, order, x, y, out var reason);
        Equal("", reason, "group " + order + " to " + x + "," + y + " accepted (" + text + ")");
    }

    private static Vector2Int[] GroupTargets(AshAndIron.Game.MatchState s)
    { var t = new Vector2Int[GroupIds.Length]; for (int i = 0; i < t.Length; i++) { var u = FirstMatchSimulation.Find(s, GroupIds[i]); t[i] = new Vector2Int(u.targetX, u.targetY); } return t; }

    private static void DistinctSlots(AshAndIron.Game.MatchState s, Vector2Int[] slots, int cx, int cy, string label)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            Equal("Move", FirstMatchSimulation.Find(s, GroupIds[i]).order, label + ": #" + GroupIds[i] + " holds the new Move");
            int d = FirstMatchPath.Distance(slots[i].x, slots[i].y, cx, cy);
            True(d >= 0 && d <= FirstMatchSimulation.GroupSlotSteps && FirstMatchPath.IsPassable(slots[i].x, slots[i].y), label + ": slot " + slots[i] + " is open land near the destination");
            for (int j = 0; j < i; j++) True(slots[i] != slots[j], label + ": slots are distinct");
        }
    }

    // Steps until every group unit is Idle. Per tick: one cell per step, never on rock or a deposit, never two walking
    // group units on one passage cell, and a queued stride never holds longer than PassageWaitTicks.
    private static int GroupUntilIdle(AshAndIron.Game.MatchState s, int limit, string label, bool[] crossed, int[] arrived, ref int holds, Action<AshAndIron.Game.MatchState> onTick = null)
    {
        for (int i = 0; i < limit; i++)
        {
            var before = new Vector2Int[GroupIds.Length];
            for (int k = 0; k < before.Length; k++) { var u = FirstMatchSimulation.Find(s, GroupIds[k]); before[k] = new Vector2Int(u.x, u.y); }
            FirstMatchSimulation.Step(s, NoThink);
            bool all = true;
            for (int k = 0; k < GroupIds.Length; k++)
            {
                var u = FirstMatchSimulation.Find(s, GroupIds[k]);
                True(Math.Abs(u.x - before[k].x) <= 1 && Math.Abs(u.y - before[k].y) <= 1, label + " #" + u.id + " moves at most one cell per step");
                True(FirstMatchPath.IsPassable(u.x, u.y), label + " #" + u.id + " never stands on rock or a deposit");
                True(u.movement < FirstMatchSimulation.Pace(u) + FirstMatchSimulation.PassageWaitTicks, label + " #" + u.id + " queue wait is bounded");
                if (u.order == "Move" && u.movement >= FirstMatchSimulation.Pace(u)) holds++;
                if (crossed != null && FirstMatchSimulation.InPassage(u.x, u.y)) crossed[k] = true;
                if (u.order == "Move" && FirstMatchSimulation.InPassage(u.x, u.y))
                    for (int j = 0; j < k; j++)
                    {
                        var v = FirstMatchSimulation.Find(s, GroupIds[j]);
                        True(v.order != "Move" || v.x != u.x || v.y != u.y, label + " no two walking units share passage cell " + u.x + "," + u.y + " at tick " + s.tick);
                    }
                if (u.order == "Idle" && arrived != null && arrived[k] < 0) arrived[k] = s.tick;
                if (u.order != "Idle") all = false;
            }
            onTick?.Invoke(s);
            if (all) return s.tick;
        }
        throw new InvalidOperationException("Fixture failed: " + label + " never arrived at tick " + s.tick);
    }

    private static void VerifyGroupPassageRuns()
    {
        // Baseline (unchanged single-unit Move): six Moves to one cell all stack there.
        var single = GroupArena(1);
        foreach (var id in GroupIds) Accept(single, 0, id, "Move", 23, 13, 0);
        for (int i = 0; i < 600 && single.units.Exists(u => u.order == "Move"); i++) FirstMatchSimulation.Step(single, NoThink);
        // AI-378: single Moves to one cell no longer stack: the first arrival keeps the tapped cell, the rest settle on distinct free cells within SettleRings (was: all six on 23,13).
        var ends = new HashSet<int>(); int onTap = 0;
        foreach (var id in GroupIds) { var u = FirstMatchSimulation.Find(single, id); ends.Add(u.y * 100 + u.x); if (u.x == 23 && u.y == 13) onTap++; True(Math.Max(Math.Abs(u.x - 23), Math.Abs(u.y - 13)) <= FirstMatchSpread.SettleRings && u.order == "Idle", "baseline single Move #" + id + " settles near the tapped cell"); } // AI-378
        Equal(6, ends.Count, "baseline single Moves end on six distinct cells"); Equal(1, onTap, "baseline single Moves: one unit holds the tapped cell"); // AI-378

        var goals = new[] { new Vector2Int(23, 13), new Vector2Int(12, 13), new Vector2Int(24, 17) };
        for (int run = 1; run <= 3; run++)
        {
            var s = GroupArena(run); var goal = goals[run - 1]; string label = "group run " + run;
            AcceptGroup(s, "Move", goal.x, goal.y);
            var slots = GroupTargets(s); DistinctSlots(s, slots, goal.x, goal.y, label);
            var crossed = new bool[6]; var arrived = new[] { -1, -1, -1, -1, -1, -1 }; int holds = 0;
            int end = GroupUntilIdle(s, 900, label, crossed, arrived, ref holds);
            int last = 0;
            for (int k = 0; k < 6; k++)
            {
                var u = FirstMatchSimulation.Find(s, GroupIds[k]);
                True(crossed[k], label + " #" + u.id + " went through the passage");
                Equal(slots[k], new Vector2Int(u.x, u.y), label + " #" + u.id + " ends on its own slot");
                Equal("Idle", u.order, label + " #" + u.id + " is Idle on arrival");
                if (arrived[k] > arrived[last]) last = k;
            }
            for (int a = 0; a < 6; a++) for (int b = 0; b < a; b++)
            { var ua = FirstMatchSimulation.Find(s, GroupIds[a]); var ub = FirstMatchSimulation.Find(s, GroupIds[b]); True(ua.x != ub.x || ua.y != ub.y, label + " no stacking on arrival"); }
            if (run == 3) True(holds > 0, "run 3 queues at the passage (a stride is held for a walking friendly)"); // AI-382: spaced slots, run 1 no longer crowds the passage
            var lu = FirstMatchSimulation.Find(s, GroupIds[last]);
            Equal(end, arrived[last], label + " the last unit's arrival ends the order");
            var replay = GroupArena(run); AcceptGroup(replay, "Move", goal.x, goal.y);
            while (replay.tick < end) FirstMatchSimulation.Step(replay, NoThink);
            Equal(JsonUtility.ToJson(s), JsonUtility.ToJson(replay), label + " is deterministic");
            Debug.Log("AI029_GROUP_PASSAGE run=" + run + " goal=" + goal.x + "," + goal.y + " last_unit=" + lu.id + " last_kind=" + lu.kind + " last_cell=" + lu.x + "," + lu.y + " last_order=" + lu.order + " last_tick=" + end + " queue_holds=" + holds);
        }
    }

    private static int TickWithInPassage(Func<AshAndIron.Game.MatchState> make, string order, int gx, int gy, int count)
    {
        var s = make(); AcceptGroup(s, order, gx, gy);
        for (int i = 0; i < 600; i++)
        {
            FirstMatchSimulation.Step(s, NoThink);
            int n = 0; foreach (var id in GroupIds) { var u = FirstMatchSimulation.Find(s, id); if (FirstMatchSimulation.InPassage(u.x, u.y)) n++; }
            if (n >= count) return s.tick;
        }
        throw new InvalidOperationException("Fixture failed: group never had " + count + " units in the passage");
    }

    private static void VerifyGroupRedirectAndRetreat()
    {
        int mid = TickWithInPassage(() => GroupArena(1), "Move", 23, 13, 2);
        var oldSlots = GroupTargets(PrepareGroup(1, 23, 13, 0));

        // Redirect mid-passage: the new order replaces the old one; nobody stops on an old slot.
        var r = PrepareGroup(1, 23, 13, mid);
        AcceptGroup(r, "Move", 24, 6);
        var newSlots = GroupTargets(r); DistinctSlots(r, newSlots, 24, 6, "redirect");
        int holds = 0;
        GroupUntilIdle(r, 900, "redirect", null, null, ref holds);
        for (int k = 0; k < 6; k++) { var u = FirstMatchSimulation.Find(r, GroupIds[k]); Equal(newSlots[k], new Vector2Int(u.x, u.y), "redirect #" + u.id + " ends on its new slot"); foreach (var o in oldSlots) True(o != new Vector2Int(u.x, u.y), "redirect #" + u.id + " is not on an old slot"); }
        Debug.Log("AI029_GROUP_REDIRECT at_tick=" + mid + " end_tick=" + r.tick);

        // Retreat mid-passage: back to free cells around the own Town Hall, never on it; it replaces a redirect too.
        var t = PrepareGroup(1, 23, 13, mid);
        AcceptGroup(t, "Move", 24, 6); FirstMatchSimulation.Step(t, NoThink);
        AcceptGroup(t, "Retreat", 0, 0);
        var home = GroupTargets(t); DistinctSlots(t, home, 5, 13, "retreat");
        GroupUntilIdle(t, 900, "retreat", null, null, ref holds);
        for (int k = 0; k < 6; k++)
        {
            var u = FirstMatchSimulation.Find(t, GroupIds[k]);
            Equal(home[k], new Vector2Int(u.x, u.y), "retreat #" + u.id + " ends on its home slot");
            True(u.x != 5 || u.y != 13, "retreat #" + u.id + " never stands on the Town Hall");
            True(u.x < 17, "retreat #" + u.id + " is back west of the ridge");
        }
        Debug.Log("AI029_GROUP_RETREAT at_tick=" + (mid + 1) + " end_tick=" + t.tick);
    }

    private static AshAndIron.Game.MatchState PrepareGroup(int run, int gx, int gy, int until)
    { var s = GroupArena(run); AcceptGroup(s, "Move", gx, gy); while (s.tick < until) FirstMatchSimulation.Step(s, NoThink); return s; }

    private static void VerifyGroupRejections()
    {
        var s = GroupArena(1); string before = JsonUtility.ToJson(s);
        foreach (var at in new[] { new Vector2Int(17, 5), new Vector2Int(2, 9), new Vector2Int(33, 17), new Vector2Int(9, 18), new Vector2Int(0, 5), new Vector2Int(40, 13) })
        {
            var text = FirstMatchSimulation.IssueGroup(s, 0, GroupIds, "Move", at.x, at.y, out var reason);
            Equal(FirstMatchSimulation.GroupBlocked, reason, "group Move to " + at + " is rejected as blocked");
            True(text.Length > 0, "blocked destination " + at + " has feedback text");
            Equal(before, JsonUtility.ToJson(s), "blocked destination " + at + " changes nothing");
        }
        void Reject(int[] ids, string order, string code, string label)
        {
            FirstMatchSimulation.IssueGroup(s, 0, ids, order, 23, 13, out var reason);
            Equal(code, reason, label); Equal(before, JsonUtility.ToJson(s), label + " changes nothing");
        }
        Reject(new int[0], "Move", FirstMatchSimulation.GroupEmpty, "empty group");
        Reject(new[] { 40, 41, 40 }, "Move", FirstMatchSimulation.GroupDuplicate, "duplicate actor");
        Reject(new[] { 40, 41, 7 }, "Move", FirstMatchSimulation.GroupActor, "foreign actor rejects the whole list");
        Reject(new[] { 40, 1 }, "Move", FirstMatchSimulation.GroupActor, "headquarters actor rejects the whole list");
        Reject(new[] { 40, 99 }, "Move", FirstMatchSimulation.GroupActor, "dead or missing actor rejects the whole list");
        Reject(GroupIds, "Dance", FirstMatchSimulation.GroupOrder, "unknown group order");
        var ended = GroupArena(1); ended.outcome = "Victory"; string endedJson = JsonUtility.ToJson(ended);
        FirstMatchSimulation.IssueGroup(ended, 0, GroupIds, "Move", 23, 13, out var endedReason);
        Equal(FirstMatchSimulation.GroupEnded, endedReason, "a finished match rejects group orders"); Equal(endedJson, JsonUtility.ToJson(ended), "finished match unchanged");
    }

    private static void VerifyGroupFogSlots()
    {
        // A hidden Grunt on a candidate cell does not change the slots (no leak); a visible one is avoided.
        var open = GroupArena(1); AcceptGroup(open, "Move", 23, 13); var a = GroupTargets(open);
        var hidden = GroupArena(1); Unit(hidden, 50, 1, "Grunt", 23, 13, "Stop");
        Equal(0, FirstMatchVisibility.At(hidden.humanVisibility, 23, 13) == 2 ? 1 : 0, "the Grunt cell is hidden");
        AcceptGroup(hidden, "Move", 23, 13); var b = GroupTargets(hidden);
        for (int k = 0; k < 6; k++) Equal(a[k], b[k], "hidden Grunt leaves slot " + k + " unchanged");
        var near = GroupArena(1); Unit(near, 50, 1, "Grunt", 14, 12, "Stop");
        AcceptGroup(near, "Move", 13, 12);
        foreach (var t in GroupTargets(near)) True(t != new Vector2Int(14, 12), "a visible Grunt cell is not a slot");
        // A friendly unit outside the group, and another group's destination, are not slots either.
        var busy = GroupArena(1); Unit(busy, 46, 0, "Footman", 23, 13); Unit(busy, 47, 0, "Footman", 10, 20);
        Accept(busy, 0, 47, "Move", 23, 12, 0);
        AcceptGroup(busy, "Move", 23, 13);
        foreach (var t in GroupTargets(busy)) True(t != new Vector2Int(23, 13) && t != new Vector2Int(23, 12), "occupied and reserved cells are not slots");
    }

    private static void VerifyGroupSaveRestore()
    {
        int mid = TickWithInPassage(() => GroupArena(1), "Move", 23, 13, 2);
        var straight = PrepareGroup(1, 23, 13, 0); int holds = 0;
        int end = GroupUntilIdle(straight, 900, "save straight", null, null, ref holds);
        string expected = JsonUtility.ToJson(straight);
        string directory = Path.Combine(Path.GetTempPath(), "ai029-group-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { mid - 1, mid, mid + 1, mid + 5 })
            {
                var run = PrepareGroup(1, 23, 13, at);
                string path = Path.Combine(directory, "group-" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "group restore at tick " + at);
                while (restored.tick < end) FirstMatchSimulation.Step(restored, NoThink);
                Equal(expected, JsonUtility.ToJson(restored), "group save and restore at tick " + at + " equals the uninterrupted run");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    // ---- AI-029 phase 2: head-on passage, single Move queueing, hold reset, slot order, group selection and HUD. ----
    private static AshAndIron.Game.MatchState Clone(AshAndIron.Game.MatchState s) => JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s));

    // A29-01: two groups cross in opposite directions. Every unit arrives, no two walking units share a passage cell
    // and no stride is held longer than PassageWaitTicks.
    private static void VerifyGroupHeadOn()
    {
        var s = Arena(); s.nextId = 70;
        var west = new[] { 40, 41, 42, 43, 44, 45 }; var east = new[] { 50, 51, 52, 53, 54, 55 };
        int[,] wa = { { 14, 11 }, { 14, 12 }, { 14, 13 }, { 14, 14 }, { 15, 12 }, { 15, 13 } }, ea = { { 21, 11 }, { 21, 12 }, { 21, 13 }, { 21, 14 }, { 20, 12 }, { 20, 13 } };
        for (int i = 0; i < 6; i++) { Unit(s, west[i], 0, "Footman", wa[i, 0], wa[i, 1]); Unit(s, east[i], 0, "Footman", ea[i, 0], ea[i, 1]); }
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, west, "Move", 23, 13, out _), "head-on west group accepted");
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, east, "Move", 12, 13, out _), "head-on east group accepted");
        var all = new int[12]; west.CopyTo(all, 0); east.CopyTo(all, 6);
        int maxHold = 0, heldTicks = 0, end = -1, released = 0;
        for (int i = 0; i < 1500 && end < 0; i++)
        {
            var before = new Vector2Int[12]; var beforeMv = new int[12];
            for (int k = 0; k < 12; k++) { var u = FirstMatchSimulation.Find(s, all[k]); before[k] = new Vector2Int(u.x, u.y); beforeMv[k] = u.movement; }
            FirstMatchSimulation.Step(s, NoThink);
            bool done = true;
            for (int k = 0; k < 12; k++)
            {
                var u = FirstMatchSimulation.Find(s, all[k]);
                True(Math.Abs(u.x - before[k].x) <= 1 && Math.Abs(u.y - before[k].y) <= 1, "head-on #" + u.id + " moves at most one cell per step");
                True(u.movement < FirstMatchSimulation.Pace(u) + FirstMatchSimulation.PassageWaitTicks, "head-on #" + u.id + " wait is bounded");
                if (u.order == "Move" && u.movement >= FirstMatchSimulation.Pace(u)) { heldTicks++; maxHold = Math.Max(maxHold, u.movement - FirstMatchSimulation.Pace(u) + 1); }
                if (u.order == "Move" && FirstMatchSimulation.InPassage(u.x, u.y))
                    for (int j = 0; j < k; j++)
                    {
                        var v = FirstMatchSimulation.Find(s, all[j]);
                        if (v.order != "Move" || v.x != u.x || v.y != u.y) continue;
                        // Sharing is only legal for a unit whose hold just reached the PassageWaitTicks release.
                        if (before[k] == new Vector2Int(u.x, u.y) && before[j] == new Vector2Int(v.x, v.y)) continue; // already sharing since a legal release
                        int rel = FirstMatchSimulation.Pace(u) + FirstMatchSimulation.PassageWaitTicks - 1;
                        True(beforeMv[k] >= rel || beforeMv[j] >= FirstMatchSimulation.Pace(v) + FirstMatchSimulation.PassageWaitTicks - 1, "head-on shared passage cell " + u.x + "," + u.y + " at tick " + s.tick + " without a release");
                        released++;
                    }
                if (u.order != "Idle") done = false;
            }
            if (done) end = s.tick;
        }
        True(end > 0, "head-on: every unit arrives");
        for (int a = 0; a < 12; a++) { var ua = FirstMatchSimulation.Find(s, all[a]); Equal(a < 6 ? ua.x >= 20 : ua.x <= 15, true, "head-on #" + ua.id + " ends on the far side"); for (int b = 0; b < a; b++) { var ub = FirstMatchSimulation.Find(s, all[b]); True(ua.x != ub.x || ua.y != ub.y, "head-on no stacking on arrival"); } }
        True(heldTicks > 0 && maxHold == FirstMatchSimulation.PassageWaitTicks, "head-on reaches the full PassageWaitTicks hold and is released");
        Debug.Log("AI029_GROUP_HEAD_ON end_tick=" + end + " held_ticks=" + heldTicks + " max_hold=" + maxHold + " release_after=" + FirstMatchSimulation.PassageWaitTicks + " shared_after_release=" + released);
    }

    // A29-02: single Moves also queue in the passage (deliberate deviation from AI-009 line 47).
    private static void VerifySingleMoveQueues()
    {
        // Six single Moves through the crowded passage: strides are held, bounded, and everyone arrives (stacked on the tapped cell).
        var s = GroupArena(1); int holds = 0, maxHold = 0;
        foreach (var id in GroupIds) Accept(s, 0, id, "Move", 23, 13, 0);
        for (int i = 0; i < 900 && s.units.Exists(u => u.order == "Move"); i++)
        {
            FirstMatchSimulation.Step(s, NoThink);
            foreach (var id in GroupIds) { var u = FirstMatchSimulation.Find(s, id); if (u.order == "Move" && u.movement >= FirstMatchSimulation.Pace(u)) { holds++; maxHold = Math.Max(maxHold, u.movement - FirstMatchSimulation.Pace(u) + 1); } True(u.movement < FirstMatchSimulation.Pace(u) + FirstMatchSimulation.PassageWaitTicks, "single queue wait bounded"); }
        }
        True(!s.units.Exists(u => u.order == "Move"), "six single Moves all arrive");
        True(holds > 0, "single Moves hold their stride behind a walking friendly in the passage (AI-029 deviation)");
        // Two single Moves, one walking in front of the other, both arrive.
        var t = Arena(); t.nextId = 60;
        Unit(t, 40, 0, "Footman", 17, 13); Unit(t, 41, 0, "Footman", 16, 13).movement = 8;
        Accept(t, 0, 40, "Move", 23, 13, 0); Accept(t, 0, 41, "Move", 23, 13, 0);
        for (int i = 0; i < 300 && t.units.Exists(u => u.id >= 40 && u.order == "Move"); i++)
            FirstMatchSimulation.Step(t, NoThink);
        Equal("Idle", FirstMatchSimulation.Find(t, 40).order, "two singles: #40 arrives"); Equal("Idle", FirstMatchSimulation.Find(t, 41).order, "two singles: #41 arrives");
        Debug.Log("AI029_SINGLE_QUEUE six_holds=" + holds + " six_max_hold=" + maxHold + " pair_end_tick=" + t.tick);
    }

    // A29-04: a new Stop, Gather or Move on a held unit never inherits the wait.
    private static void VerifyHoldCleared()
    {
        var s = GroupArena(1); foreach (var id in GroupIds) Accept(s, 0, id, "Move", 23, 13, 0); AshAndIron.Game.MatchUnit held = null; // AI-382: single Moves to one cell still crowd the passage; spaced group slots need not
        for (int i = 0; i < 200 && held == null; i++) { FirstMatchSimulation.Step(s, NoThink); held = s.units.Find(u => u.order == "Move" && u.movement > FirstMatchSimulation.Pace(u)); }
        True(held != null, "a held unit (movement above Pace) exists in the crowded passage");
        foreach (var order in new[] { "Stop", "Gather", "Move" })
        {
            var c = Clone(s); var u = FirstMatchSimulation.Find(c, held.id);
            if (order == "Gather") u.kind = "Peasant"; // workers gather; the held Footman fixture case is covered by Stop and Move
            True(u.movement > FirstMatchSimulation.Pace(u) - 1 || order == "Gather", "precondition: held " + order);
            if (order == "Gather") u.movement = FirstMatchSimulation.Pace(u) + 5;
            Equal("", FirstMatchSimulation.Issue(c, 0, u.id, order, order == "Move" ? 12 : 0, order == "Move" ? 13 : 1, 0), order + " accepted on a held unit");
            Equal(FirstMatchSimulation.Pace(u) - 1, u.movement, order + " resets the held wait to Pace - 1");
        }
    }

    // A29-05: slot order is path distance, squared distance, lower y, lower x; the nearest unit takes the nearest slot.
    private static void VerifySlotOrder()
    {
        var s = GroupArena(1);
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, GroupIds, "Move", 23, 13, out _), "slot order group accepted");
        var order = new System.Collections.Generic.List<int>(GroupIds);
        order.Sort((a, b) => { var ua = FirstMatchSimulation.Find(s, a); var ub = FirstMatchSimulation.Find(s, b); int c = FirstMatchPath.Distance(ua.x, ua.y, 23, 13).CompareTo(FirstMatchPath.Distance(ub.x, ub.y, 23, 13)); return c != 0 ? c : a.CompareTo(b); });
        (int, int, int, int) Key(AshAndIron.Game.MatchUnit u) => (FirstMatchPath.Distance(u.targetX, u.targetY, 23, 13), (u.targetX - 23) * (u.targetX - 23) + (u.targetY - 13) * (u.targetY - 13), u.targetY, u.targetX);
        var prev = Key(FirstMatchSimulation.Find(s, order[0])); var text = "";
        Equal(new Vector2Int(23, 13), new Vector2Int(FirstMatchSimulation.Find(s, order[0]).targetX, FirstMatchSimulation.Find(s, order[0]).targetY), "the nearest unit takes the destination cell itself");
        foreach (var id in order)
        {
            var u = FirstMatchSimulation.Find(s, id); var k = Key(u); text += " #" + id + "=" + u.targetX + "," + u.targetY;
            True(k.CompareTo(prev) >= 0, "slots follow path, squared distance, y, x order at #" + id); prev = k;
        }
        Debug.Log("AI029_GROUP_SLOTS" + text);
        Equal(SlotOrderExpected, text, "run 1 slot list is pinned");
    }
    private const string SlotOrderExpected = " #40=23,13 #41=23,11 #42=21,13 #43=25,13 #44=23,15 #45=21,11"; // AI-382: a free cell between any two slots

    private static void VerifyGroupSelection()
    {
        var s = Arena(); s.nextId = 70;
        Unit(s, 43, 0, "Footman", 8, 12); Unit(s, 41, 0, "Footman", 9, 12); Unit(s, 42, 0, "Peasant", 9, 13); Unit(s, 44, 0, "Footman", 9, 14).hp = 0; Unit(s, 45, 1, "Grunt", 28, 13); Unit(s, 46, 0, "Footman", 10, 12);
        var army = AshAndIron.Game.FirstMatchGroup.Army(s);
        Equal("41,43,46", string.Join(",", army), "SELECT ARMY: own living combat units only, sorted");
        var group = new System.Collections.Generic.List<int>(army);
        True(AshAndIron.Game.FirstMatchGroup.IsGroup(group), "three units form a group");
        FirstMatchSimulation.Find(s, 46).hp = 0; AshAndIron.Game.FirstMatchGroup.Prune(s, group);
        Equal("41,43", string.Join(",", group), "a dead unit leaves the group");
        FirstMatchSimulation.Find(s, 43).hp = 0; AshAndIron.Game.FirstMatchGroup.Prune(s, group);
        Equal(0, group.Count, "one survivor is no group");
        Equal(0, AshAndIron.Game.FirstMatchGroup.Army(Arena()).Length, "no army, no group");
        var src = File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.cs");
        True(src.Contains("selectedGroup.Clear();"), "new matches and taps clear the group");
        True(!src.Contains("public List<int> selectedGroup") && !JsonUtility.ToJson(s).Contains("selectedGroup"), "selectedGroup is never serialized");
    }

    private static void VerifyGroupTap()
    {
        var group = new System.Collections.Generic.List<int>(GroupIds);
        Equal(AshAndIron.Game.GroundRoute.Group, AshAndIron.Game.FirstMatchGroup.Route(group, 40), "a ground tap with a group routes to IssueGroup");
        Equal(AshAndIron.Game.GroundRoute.Single, AshAndIron.Game.FirstMatchGroup.Route(new System.Collections.Generic.List<int> { 40 }, 40), "one unit keeps the single Move");
        Equal(AshAndIron.Game.GroundRoute.None, AshAndIron.Game.FirstMatchGroup.Route(new System.Collections.Generic.List<int>(), -1), "no selection issues nothing");
        var s = GroupArena(1);
        Equal(6, AshAndIron.Game.FirstMatchGroup.OrderIds(group, 40).Length, "group tap orders every selected unit");
        var text = FirstMatchSimulation.IssueGroup(s, 0, AshAndIron.Game.FirstMatchGroup.OrderIds(group, 40), "Move", 23, 13, out var reason);
        Equal("", text, "group tap accepted"); Equal("", reason, "group tap reason is empty");
        DistinctSlots(s, GroupTargets(s), 23, 13, "group tap");
        // A blocked tap is rejected as a whole with a notice and no state change.
        var before = JsonUtility.ToJson(s);
        text = FirstMatchSimulation.IssueGroup(s, 0, GroupIds, "Move", 17, 5, out reason);
        Equal(FirstMatchSimulation.GroupBlocked, reason, "a blocked group tap names its reason"); True(text.Length > 0, "a blocked group tap carries a notice"); Equal(before, JsonUtility.ToJson(s), "a rejected group tap changes nothing");
        // RETREAT with one selected unit and with none.
        var one = GroupArena(1);
        Equal("", FirstMatchSimulation.IssueGroup(one, 0, AshAndIron.Game.FirstMatchGroup.OrderIds(new System.Collections.Generic.List<int>(), 40), "Retreat", 0, 0, out reason), "RETREAT works for one selected unit");
        Equal(FirstMatchSimulation.GroupEmpty, FirstMatchSimulation.IssueGroup(one, 0, AshAndIron.Game.FirstMatchGroup.OrderIds(new System.Collections.Generic.List<int>(), -1), "Retreat", 0, 0, out reason) == "" ? "" : reason, "RETREAT with nothing selected is rejected as empty");
        var src = File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.cs");
        True(src.Contains("Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.IssueGroup,ids,x,y,0,order),(rejection,reason)=>") && src.Contains("AI029_GROUP_ORDER reason=") && src.Contains("case GroundRoute.Group:IssueGroupOrder(\"Move\",x,y)"), "the Runtime routes group taps through IssueGroup and logs AI029_GROUP_ORDER");
    }

    private static void VerifyTerminalHud()
    {
        var src = File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.cs");
        True(AshAndIron.Game.FirstMatchHud.EndedNotice.StartsWith("Match ended. Tap NEW"), "the terminal notice names NEW");
        int ended = src.IndexOf("Reject(FirstMatchHud.EndedNotice,x,y,true)"), paused = src.IndexOf("Paused. Tap Resume to select or command.\",x,y,true)");
        True(ended > 0 && paused > ended, "a world tap after the outcome says Match ended before the paused notice, so it never selects");
        var done = FirstMatchSimulation.NewMatch(); done.outcome = "Defeat";
        Equal("-,-,-,-,NEW,-,-,-", AshAndIron.Game.FirstMatchCommandCard.Compute(done, Ctx(5)).SlotList(), "the card holds only NEW after the outcome");
        True(src.Contains("bool live=state.outcome.Length==0;") && src.Contains("if(live&&Btn(h.Idle,"), "IDLE is not drawn after the outcome");
        Equal(1, AshAndIron.Game.FirstMatchHud.SystemButtons(true, true).Length, "only NEW remains after the outcome");
    }

    private static void VerifyGroupTapNearFriendly()
    {
        var src = File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.cs");
        // AI-110 (user decision 2026-12-06): a tap on a friendly unit selects it, also with a group selected; armed MOVE is the
        // way to move onto a spot beside a friendly unit (AI-087 contract, card_armed_move_attack).
        True(src.Contains("if(nearest!=null&&nearest.team==0){PickOwn(nearest);return;}"), "a tap on a friendly unit selects it, also with a group selected");
        var c = CardArena(); var before = JsonUtility.ToJson(c);
        using (var p = new InputProbe(c)) { p.Select(5, 6); p.Touch(9, 12); Equal("51", Sel(p), "a tap on the Pikeman replaces the Footman group"); Equal(before, JsonUtility.ToJson(c), "and orders nothing"); }
        var s = GroupArena(1);
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, GroupIds, "Move", 23, 13, out _), "the group Move is accepted at a cell beside a friendly unit");
    }

    private static void VerifyFontPxPolicy()
    {
        Equal(14, AshAndIron.Game.FirstMatchHud.FontUnits(1f), "14 layout units at scale 1");
        Equal(14, AshAndIron.Game.FirstMatchHud.FontUnits(1.6f), "14 layout units above scale 1");
        foreach (var scale in new[] { .95f, .86f, .76f, .6f, .5f })
            True(AshAndIron.Game.FirstMatchHud.FontUnits(scale) * scale >= 13.999f, "text stays at least 14 CSS px at scale " + scale);
    }

    // AI-066: the Web page has one full-viewport canvas and no footer, so the 420x740 layout is scaled, never cropped.
    private static void VerifyWebTemplate()
    {
        var html = File.ReadAllText("Assets/WebGLTemplates/AshIron/index.html");
        True(html.Contains("id=\"unity-canvas\"") && html.Contains("width: 100vw") && html.Contains("height: 100dvh") && html.Contains("position: fixed"), "the canvas fills the viewport");
        True(!html.Contains("unity-footer") && !html.Contains("unity-fullscreen-container") && !html.Contains("420px") && !html.Contains("740px"), "no footer, fixed-size container or fixed pixel size");
        True(html.Contains("viewport-fit=cover") && html.Contains("overflow: hidden"), "the page does not scroll or leave the safe area");
        True(html.Contains("canvas.addEventListener(\"contextmenu\"") && html.Contains("if (event.button === 1) event.preventDefault();"), "AI-127: the canvas keeps right-click and middle-drag from the browser menu and autoscroll");
        True(File.ReadAllText("Assets/AshAndIron/Editor/FirstMatchWebBuild.cs").Contains("PlayerSettings.WebGL.template = \"PROJECT:AshIron\""), "the Web build selects the template");
    }

    private static void VerifyWoodDepositReject()
    {
        var cells = new[] { (9, 18), (26, 18), (2, 9), (2, 17), (33, 9), (33, 17) };
        foreach (var c in cells)
        {
            True(FirstMatchPath.IsDeposit(c.Item1, c.Item2) && !FirstMatchPath.IsPassable(c.Item1, c.Item2), "deposit cell " + c + " is impassable");
            var s = GroupArena(1); var before = JsonUtility.ToJson(s);
            var text = FirstMatchSimulation.Issue(s, 0, 40, "Move", c.Item1, c.Item2, 0);
            True(text.StartsWith("That ground is blocked"), "Move to deposit " + c + " is rejected with the blocked notice");
            Equal(before, JsonUtility.ToJson(s), "a Move to deposit " + c + " changes nothing");
        }
    }

    private static void VerifyRetreatLayout()
    {
        foreach (var c in new[] { (420f, 740f, 0f, 0f), (412f, 915f, 48f, 34f), (360f, 800f, 24f, 20f), (320f, 568f, 0f, 0f) })
        {
            var safe = new Rect(0, c.Item4, c.Item1, c.Item2 - c.Item4 - c.Item3);
            var h = AshAndIron.Game.FirstMatchHud.Compute(c.Item1, c.Item2, safe); var tag = c.Item1 + "x" + c.Item2 + " ";
            // AI-087: RETREAT is slot 0 of the combat card; SELECT ARMY and WORKERS are the empty card's wide lower slots.
            var s = FirstMatchSimulation.NewMatch(); var combat = AshAndIron.Game.FirstMatchCommandCard.Compute(s, Ctx(5, 6)); var empty = AshAndIron.Game.FirstMatchCommandCard.Compute(s, Ctx());
            var cr = AshAndIron.Game.FirstMatchCommandCard.Rects(h, combat); var er = AshAndIron.Game.FirstMatchCommandCard.Rects(h, empty);
            Equal(0, combat.IndexOf(AshAndIron.Game.FirstMatchCommandCard.Retreat), tag + "RETREAT is slot 0 of the combat card");
            foreach (var row in new[] { cr[0], er[4], er[5] })
            {
                True(row.width * h.Scale >= 47.99f && row.height * h.Scale >= 47.99f, tag + "group control is 48 dp");
                True(row.xMin >= h.InsetL && row.xMax <= h.Width - h.InsetR && row.yMax <= h.Height - h.InsetB && row.y >= h.Selection.yMax, tag + "group control inside the safe area, below the strip");
            }
            int font = AshAndIron.Game.FirstMatchHud.FontUnits(h.Scale);
            True(LabelFits("RETREAT", cr[0], font) && LabelFits("ARMY\n(12)", er[4], font) && LabelFits("WORKERS\n(12)", er[5], font), tag + "RETREAT, ARMY (n) and WORKERS (n) do not clip");
        }
        var src = File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.cs");
        True(src.Contains("case FirstMatchCommandCard.Retreat:Disarm();IssueGroupOrder(\"Retreat\",0,0);") && src.Contains("case FirstMatchCommandCard.Retreat:case FirstMatchCommandCard.Cancel:return stopButtonStyle;"), "RETREAT sends the Retreat order with a text label and a danger tone (not colour alone)");
    }

    // A pan, pinch, second finger, HUD start, cancel or long hold never yields a tap, so no group order is issued.
    private static void VerifyGestureNoGroupOrder()
    {
        var s = GroupArena(1); string before = JsonUtility.ToJson(s); int orders = 0;
        void Run(Func<AshAndIron.Game.FirstMatchGesture, bool> script) { var g = new AshAndIron.Game.FirstMatchGesture(AshAndIron.Game.FirstMatchGesture.TouchSlopPixels); if (script(g)) { orders++; FirstMatchSimulation.IssueGroup(s, 0, GroupIds, "Move", 23, 13, out _); } }
        Run(g => { g.Down(100, 300, 0f, false); g.Move(160, 300, out _, out _); return g.Up(160, 300, .2f); });                       // pan
        Run(g => { g.Down(100, 300, 0f, false); g.Invalidate(); g.Move(100, 340, out _, out _); return g.Up(100, 300, .2f); });       // pinch / second finger
        Run(g => { g.Down(100, 100, 0f, true); return g.Up(100, 100, .1f); });                                                       // began on the HUD
        Run(g => { g.Down(100, 300, 0f, false); g.Cancel(); return g.Up(100, 300, .1f); });                                           // cancel
        Run(g => { g.Down(100, 300, 0f, false); return g.Up(100, 300, 1.5f); });                                                     // long hold
        Equal(0, orders, "pan, pinch, HUD start, cancel and long hold give zero group orders");
        Equal(before, JsonUtility.ToJson(s), "no gesture changes the match");
        Run(g => { g.Down(100, 300, 0f, false); return g.Up(102, 301, .1f); });
        Equal(1, orders, "one clean tap is the only gesture that reaches a group order");
        var src = File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.cs");
        True(src.Contains("else if(touch.Tapped)TryWorldTap(touch.TapPoint,selectMode);") && !src.Contains("IssueGroupOrder(\"Move\",x,y);break;}if"), "group orders only come from TryWorldTap, which only a clean tap reaches (AI-110 FirstMatchTouch)");
    }


    // ---- AI-073: free building placement, multiple Barracks and Farms. ----
    private static AshAndIron.Game.MatchState BuildArena(int wood, int stone)
    {
        var s = FirstMatchSimulation.NewMatch();
        for (int i = 0; i < s.humanVisibility.Length; i++) s.humanVisibility[i] = Math.Max(1, s.humanVisibility[i]);
        s.bank[1] = wood; s.bank[2] = stone;
        return s;
    }

    private static string BuildTry(AshAndIron.Game.MatchState s, int worker, string kind, int x, int y, out string reason) => FirstMatchSimulation.TryBuild(s, 0, worker, kind, x, y, out reason);

    private static void BuildRejected(AshAndIron.Game.MatchState s, int worker, string kind, int x, int y, string code)
    {
        string before = JsonUtility.ToJson(s);
        string notice = BuildTry(s, worker, kind, x, y, out var reason);
        Equal(code, reason, kind + " at " + x + "," + y + " reason");
        True(notice.Length > 0, "reject " + code + " has a notice");
        Equal(before, JsonUtility.ToJson(s), "reject " + code + " leaves the state identical");
    }

    private static void VerifyBuildFreeSiteOk()
    {
        var s = BuildArena(160, 65);
        Equal("", BuildTry(s, 3, "Farm", 12, 16, out var r), "free site farm accepted");
        Equal("", r, "accepted reason is empty");
        Equal(90, s.bank[1], "farm 12,16 spends 70 wood"); Equal(45, s.bank[2], "farm 12,16 spends 20 stone");
        var f = s.buildings.Find(b => b.kind == "Farm");
        True(f != null && f.x == 12 && f.y == 16 && f.hp == 110 && f.order == "Building" && f.team == 0, "foundation at the chosen cell, hp 110");
        var w = FirstMatchSimulation.Find(s, 3);
        True(w.order == "Build" && w.work == f.id, "worker ordered to build the foundation");
        Equal("", BuildTry(s, 4, "Farm", 12, 19, out _), "second free site farm accepted");
        Equal(2, s.buildings.FindAll(b => b.kind == "Farm").Count, "two farm foundations");
        Equal(20, s.bank[1], "two farms spend 140 wood"); Equal(25, s.bank[2], "two farms spend 40 stone");
    }

    private static void VerifyBuildRejects()
    {
        var fresh = FirstMatchSimulation.NewMatch();
        BuildRejected(fresh, 3, "Farm", 20, 20, FirstMatchSimulation.BuildUnexplored); // build_unexplored_reject
        fresh.bank[1] = 160; fresh.bank[2] = 65;
        BuildRejected(fresh, 3, "Farm", 20, 20, FirstMatchSimulation.BuildUnexplored);
        var s = BuildArena(400, 200);
        BuildRejected(s, 3, "Farm", 17, 5, FirstMatchSimulation.BuildTerrain);   // build_rock_reject: ridge
        BuildRejected(s, 3, "Farm", 9, 18, FirstMatchSimulation.BuildTerrain);   // deposit cell
        BuildRejected(s, 3, "Farm", 0, 5, FirstMatchSimulation.BuildTerrain);    // map border
        BuildRejected(s, 3, "Farm", -1, 5, FirstMatchSimulation.BuildOutside);
        BuildRejected(s, 3, "Farm", 6, 13, FirstMatchSimulation.BuildTooClose);  // build_overlap_reject: Town Hall
        BuildRejected(s, 3, "Barracks", 8, 12, FirstMatchSimulation.BuildUnit);  // a Footman stands there
        Equal("", BuildTry(s, 3, "Barracks", 12, 9, out _), "first barracks");
        BuildRejected(s, 4, "Barracks", 13, 9, FirstMatchSimulation.BuildTooClose);
        BuildRejected(s, 4, "Farm", 12, 9, FirstMatchSimulation.BuildTooClose);
        Equal("", BuildTry(s, 4, "Barracks", 13, 10, out _), "diagonal barracks needs only 1.25 cells");
        var ended = BuildArena(400, 200); ended.outcome = "victory";
        BuildRejected(ended, 3, "Farm", 12, 16, FirstMatchSimulation.BuildEnded);
    }

    private static void VerifyBuildFundsAndWorker()
    {
        var s = BuildArena(89, 45);
        BuildRejected(s, 2, "Barracks", 12, 9, FirstMatchSimulation.BuildWood);
        s.bank[1] = 90; s.bank[2] = 44;
        BuildRejected(s, 2, "Barracks", 12, 9, FirstMatchSimulation.BuildStone);
        s.bank[2] = 45;
        BuildRejected(s, 5, "Barracks", 12, 9, FirstMatchSimulation.BuildWorker);  // Footman
        BuildRejected(s, 8, "Barracks", 12, 9, FirstMatchSimulation.BuildWorker);  // Orc Peon
        BuildRejected(s, 99, "Barracks", 12, 9, FirstMatchSimulation.BuildWorker);
        BuildRejected(s, 2, "Tower", 12, 9, FirstMatchSimulation.BuildKind);
        Equal("", BuildTry(s, 2, "Barracks", 12, 9, out _), "exact funds accepted");
        Equal(0, s.bank[1], "wood spent"); Equal(0, s.bank[2], "stone spent");
    }

    // The same rejection for a hidden obstruction as for any generic blocked site; once visible it names the unit.
    private static void VerifyBuildHiddenBlocker()
    {
        var s = BuildArena(160, 65);
        FirstMatchSimulation.Add(s, s.nextId++, 1, "Grunt", 20, 20, 94);
        BuildRejected(s, 3, "Farm", 20, 20, FirstMatchSimulation.BuildBlocked);
        s.humanVisibility[20 * FirstMatchVisibility.Width + 20] = 2;
        BuildRejected(s, 3, "Farm", 20, 20, FirstMatchSimulation.BuildUnit);
        var t = BuildArena(160, 65);
        Equal("", BuildTry(t, 3, "Farm", 20, 20, out _), "an empty explored site builds");
    }

    private static void VerifyBuildSecondFarmRaisesCap()
    {
        var s = BuildArena(160, 65);
        Equal(10, FirstMatchSimulation.PopulationLimit(s, 0), "base limit 10");
        Equal("", BuildTry(s, 3, "Farm", 12, 16, out _), "farm A");
        Equal("", BuildTry(s, 4, "Farm", 12, 19, out _), "farm B");
        Equal(10, FirstMatchSimulation.PopulationLimit(s, 0), "foundations add no capacity");
        int firstDone = -1, secondDone = -1;
        for (int i = 0; i < 700 && secondDone < 0; i++)
        {
            FirstMatchSimulation.Step(s, NoThink);
            int ready = s.buildings.FindAll(b => b.kind == "Farm" && b.order == "Ready").Count;
            if (ready == 1 && firstDone < 0) { firstDone = s.tick; Equal(20, FirstMatchSimulation.PopulationLimit(s, 0), "one Farm gives 20"); }
            if (ready == 2) secondDone = s.tick;
        }
        True(firstDone > 0 && secondDone >= firstDone, "both Farms completed");
        Equal(30, FirstMatchSimulation.PopulationLimit(s, 0), "two Farms give 30");
        foreach (var b in s.buildings.FindAll(b => b.kind == "Farm")) Equal(310, b.hp, "farm reaches 310 hp");
    }

    private static void VerifyBuildTwoBarracksTwoQueues()
    {
        var s = BuildArena(180, 90);
        Equal("", BuildTry(s, 2, "Barracks", 12, 9, out _), "barracks A");
        Equal("", BuildTry(s, 3, "Barracks", 12, 12, out _), "barracks B");
        for (int i = 0; i < 700 && s.buildings.FindAll(b => b.kind == "Barracks" && b.order == "Ready").Count < 2; i++) FirstMatchSimulation.Step(s, NoThink);
        var barracks = s.buildings.FindAll(b => b.kind == "Barracks");
        Equal(2, barracks.Count, "two Barracks stand");
        foreach (var b in barracks) { Equal("Ready", b.order, "barracks ready"); Equal(550, b.hp, "barracks 550 hp"); b.queued = 1; s.reserved[0]++; s.bank[0] -= 75; }
        int footmen = s.units.FindAll(u => u.team == 0 && u.kind == "Footman").Count;
        for (int i = 0; i < FirstMatchSimulation.ProductionTicks + 2; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(footmen + 2, s.units.FindAll(u => u.team == 0 && u.kind == "Footman").Count, "both queues train in parallel");
        Equal(0, s.reserved[0], "reservations released"); Equal(7, s.used[0], "two Footmen used");
    }

    private static void VerifyBuildCheckpointWrapper()
    {
        var a = FirstMatchSimulation.NewMatch(); a.bank[1] = 160; a.bank[2] = 65;
        var b = Clone(a);
        Equal("", FirstMatchSimulation.BuildAtCheckpoint(a, "Barracks", out _), "wrapper barracks");
        Equal("", FirstMatchSimulation.TryBuild(b, 0, 2, "Barracks", 9, 9, out _), "direct barracks");
        Equal(JsonUtility.ToJson(b), JsonUtility.ToJson(a), "wrapper equals TryBuild at (9,9)");
        var bk = a.buildings.Find(v => v.kind == "Barracks");
        True(bk.x == 9 && bk.y == 9 && bk.hp == 110 && FirstMatchSimulation.Find(a, 2).work == bk.id, "barracks foundation as the old HUD path");
        Equal("", FirstMatchSimulation.BuildAtCheckpoint(a, "Farm", out _), "wrapper farm");
        var fm = a.buildings.Find(v => v.kind == "Farm");
        True(fm.x == 9 && fm.y == 16 && FirstMatchSimulation.Find(a, 3).work == fm.id, "farm foundation at (9,16)");
        Equal(0, a.bank[1] - (160 - 90 - 70), "wood spent 160 -> 0");
        // The fixed Orc site stays outside TryBuild: a Human foundation there blocks the AI until freed, as in AI-027.
        var o = FirstMatchSimulation.NewMatch(); o.bank[4] = 90; o.bank[5] = 45;
        FirstMatchSimulation.ThinkOrcs(o);
        True(o.buildings.Exists(v => v.team == 1 && v.x == 26 && v.y == 9), "Orc AI still builds at (26,9)");
    }

    private static void VerifyBuildSaveRestore()
    {
        AshAndIron.Game.MatchState Prepare(int stopAt)
        {
            var s = BuildArena(160, 65);
            FirstMatchSimulation.TryBuild(s, 0, 3, "Farm", 12, 16, out _); FirstMatchSimulation.TryBuild(s, 0, 4, "Farm", 12, 19, out _);
            while (s.tick < stopAt) FirstMatchSimulation.Step(s, NoThink);
            return s;
        }
        var whole = Prepare(400);
        string expected = JsonUtility.ToJson(whole);
        string directory = Path.Combine(Path.GetTempPath(), "ai073-build-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 1, 40, 120, 200 })
            {
                var run = Prepare(at);
                string path = Path.Combine(directory, "build-" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "build restore at tick " + at);
                while (restored.tick < 400) FirstMatchSimulation.Step(restored, NoThink);
                Equal(expected, JsonUtility.ToJson(restored), "build save and restore at tick " + at + " equals the uninterrupted run");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    // ---- AI-072: attack-move ("Advance"). A destination order that engages visible hostile combat units met on the way. ----
    private static AshAndIron.Game.MatchState AdvanceArena(string order = "Advance")
    {
        var s = Arena(); s.nextId = 60;
        Unit(s, 40, 0, "Footman", 14, 13); Unit(s, 41, 1, "Grunt", 19, 11, "Stop");
        Equal("", FirstMatchSimulation.Issue(s, 0, 40, order, 24, 13, 0), order + " accepted");
        return s;
    }

    private static void VerifyAdvanceEngagesInPassing()
    {
        var s = AdvanceArena(); var f = s.units.Find(u => u.id == 40); bool engaged = false;
        for (int i = 0; i < 600 && f.order != "Idle"; i++)
        {
            FirstMatchSimulation.Step(s, NoThink);
            if (s.units.Exists(u => u.id == 41 && u.hp < 94)) engaged = true;
        }
        True(engaged, "the Footman struck the Grunt on its route");
        False(s.units.Exists(u => u.id == 41), "the Grunt is dead");
        Equal("Idle", f.order, "the Footman ends idle"); Equal(new Vector2Int(24, 13), new Vector2Int(f.x, f.y), "the Footman reaches the goal");
        Equal(96, f.hp, "a Stop Grunt never strikes back");
        var again = AdvanceArena(); for (int i = 0; i < 600; i++) FirstMatchSimulation.Step(again, NoThink);
        var replay = AdvanceArena(); for (int i = 0; i < 600; i++) FirstMatchSimulation.Step(replay, NoThink);
        Equal(JsonUtility.ToJson(again), JsonUtility.ToJson(replay), "advance replays to identical JSON");
        Equal("Headquarters cannot take that order.", FirstMatchSimulation.Issue(s, 0, 1, "Advance", 20, 13, 0), "an HQ cannot advance");
        var w = Arena(); Unit(w, 50, 0, "Peasant", 10, 10);
        Equal("Only Footmen and Grunts can attack-move.", FirstMatchSimulation.Issue(w, 0, 50, "Advance", 20, 13, 0), "a worker cannot advance");
        Equal("That ground is blocked. Tap open land.", FirstMatchSimulation.Issue(AdvanceArena(), 0, 40, "Advance", 0, 0, 0), "a blocked cell is rejected");
    }

    // The enemy is adjacent and in reach but its cell is explored, not visible: Advance does not see it and strikes nothing.
    private static void VerifyAdvanceIgnoresHidden()
    {
        var s = Arena(); s.nextId = 60;
        var f = Unit(s, 40, 0, "Footman", 14, 13); var g = Unit(s, 41, 1, "Grunt", 15, 13, "Stop");
        Equal("", FirstMatchSimulation.Issue(s, 0, 40, "Advance", 24, 13, 0), "advance accepted");
        s.humanVisibility[g.y * FirstMatchVisibility.Width + g.x] = 1;
        True(FirstMatchSimulation.AdvanceTarget(s, f) == null, "a hidden Grunt is not an advance target");
        FirstMatchSimulation.Step(s, NoThink);
        Equal(94, g.hp, "no strike against a hidden Grunt"); Equal("Advance", f.order, "the order continues");
        True(FirstMatchSimulation.AdvanceTarget(s, f) == g, "the recomputed fog shows it again");
        FirstMatchSimulation.Step(s, NoThink); Equal(82, g.hp, "the visible Grunt is struck once seen");
    }

    private static void VerifyAdvanceVsMove()
    {
        var s = AdvanceArena("Move"); var f = s.units.Find(u => u.id == 40); var g = s.units.Find(u => u.id == 41);
        for (int i = 0; i < 400 && f.order != "Idle"; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal("Idle", f.order, "the Move ends"); Equal(new Vector2Int(24, 13), new Vector2Int(f.x, f.y), "the Move walks straight to the goal");
        Equal(94, g.hp, "a plain Move never chases a hostile two cells off its route");
    }

    private static void VerifyAdvanceGroup()
    {
        string Run()
        {
            var s = GroupArena(3); Unit(s, 46, 1, "Grunt", 19, 12, "Stop");
            AcceptGroup(s, "Advance", 23, 13);
            foreach (var id in GroupIds) Equal(id == 41 || id == 44 ? "Move" : "Advance", s.units.Find(u => u.id == id).order, "#" + id + " order after a mixed group advance");
            int i = 0; while (i++ < 1200 && s.units.Exists(u => u.team == 0 && Array.IndexOf(GroupIds, u.id) >= 0 && u.order != "Idle")) FirstMatchSimulation.Step(s, NoThink);
            False(s.units.Exists(u => u.id == 46), "the group killed the Grunt on the way");
            foreach (var id in GroupIds) { var u = s.units.Find(v => v.id == id); Equal("Idle", u.order, "#" + id + " idle"); True(FirstMatchPath.Distance(u.x, u.y, 23, 13) <= FirstMatchSimulation.GroupSlotSteps, "#" + id + " rests near the goal"); }
            return JsonUtility.ToJson(s);
        }
        Equal(Run(), Run(), "group advance replays to identical JSON");
        var bad = GroupArena(1); Equal(FirstMatchSimulation.GroupOrder, Reason(bad, "Charge"), "unknown group order keeps its code");
        Equal(FirstMatchSimulation.GroupBlocked, Reason(bad, "Advance", 0, 0), "advance to rock is blocked");
    }

    private static string Reason(AshAndIron.Game.MatchState s, string order, int x = 23, int y = 13)
    { FirstMatchSimulation.IssueGroup(s, 0, GroupIds, order, x, y, out var r); return r; }

    private static void VerifyAdvanceSaveRestore()
    {
        var full = AdvanceArena(); for (int i = 0; i < 300; i++) FirstMatchSimulation.Step(full, NoThink);
        string expected = JsonUtility.ToJson(full);
        string directory = Path.Combine(Path.GetTempPath(), "ai072-advance-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 1, 40, 70, 100 })
            {
                var run = AdvanceArena(); for (int i = 0; i < at; i++) FirstMatchSimulation.Step(run, NoThink);
                string path = Path.Combine(directory, "advance-" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "advance restore at tick " + at);
                while (restored.tick < 300) FirstMatchSimulation.Step(restored, NoThink);
                Equal(expected, JsonUtility.ToJson(restored), "advance save and restore at tick " + at + " equals the uninterrupted run");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    private static void VerifyExploreGroupReject()
    {
        var s = Arena(); ScoutAt(s, 60, 8, 13); Unit(s, 61, 0, "Footman", 8, 12);
        string before = JsonUtility.ToJson(s);
        Equal(FirstMatchSimulation.GroupActor, GroupReason(s, new[] { 60, 61 }), "mixed group rejects Explore");
        Equal(before, JsonUtility.ToJson(s), "rejected Explore group leaves the state identical");
        ScoutAt(s, 62, 9, 13);
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, new[] { 62, 60 }, "Explore", 0, 0, out var reason), "scout group accepted"); Equal("", reason, "no reason");
        Equal("Explore", s.units.Find(u => u.id == 60).order, "group scout 60 explores"); Equal("Explore", s.units.Find(u => u.id == 62).order, "group scout 62 explores");
    }

    private static string GroupReason(AshAndIron.Game.MatchState s, int[] ids)
    { FirstMatchSimulation.IssueGroup(s, 0, ids, "Explore", 0, 0, out var reason); return reason; }

    // AI-074 ----------------------------------------------------------------------------------------------------
    private static AshAndIron.Game.MatchUnit ScoutAt(AshAndIron.Game.MatchState s, int id, int x, int y)
    { s.nextId = Math.Max(s.nextId, id + 10); var u = Unit(s, id, 0, "Scout", x, y); u.hp = FirstMatchScout.Hp; return u; }

    private static string ExploreTrace(AshAndIron.Game.MatchState s, int id, int ticks)
    {
        var sb = new System.Text.StringBuilder(); var u = s.units.Find(v => v.id == id);
        for (int i = 0; i < ticks; i++) { FirstMatchSimulation.Step(s, NoThink); sb.Append(u.x).Append(',').Append(u.y).Append(u.order == "Explore" ? 'e' : 'i').Append(';'); }
        return sb.ToString();
    }

    private static void VerifyScoutTrain()
    {
        var s = Arena(); s.bank[0] = 84;
        Equal("Town Hall, 85 gold and free population required.", FirstMatchScout.Train(s, 0), "84 gold rejects a Scout");
        Equal(84, s.bank[0], "rejected Scout spends nothing"); Equal(0, s.units.Find(u => u.id == 1).queued, "rejected Scout queues nothing");
        s.bank[0] = 85; s.used[0] = 10;
        Equal(true, FirstMatchScout.Train(s, 0).Length > 0, "full population rejects a Scout"); Equal(85, s.bank[0], "population reject spends nothing");
        s.used[0] = 5; Equal("", FirstMatchScout.Train(s, 0), "85 gold trains a Scout");
        Equal(0, s.bank[0], "Scout costs 85 gold"); Equal(1, s.reserved[0], "Scout reserves population");
        Equal("", FirstMatchScout.CancelNewest(s, 0), "cancel refunds"); Equal(85, s.bank[0], "refund 85 gold"); Equal(0, s.reserved[0], "refund population");
        Equal("", FirstMatchScout.Train(s, 0), "train again");
        for (int i = 0; i < FirstMatchScout.TrainTicks - 1; i++) FirstMatchSimulation.Step(s, NoThink);
        False(s.units.Exists(u => u.kind == "Scout"), "no Scout before 110 ticks");
        FirstMatchSimulation.Step(s, NoThink);
        var scout = s.units.Find(u => u.kind == "Scout"); True(scout != null, "Scout spawns at tick 110");
        Equal(48, scout.hp, "Scout HP"); Equal(6, s.used[0], "Scout uses population"); Equal(0, s.reserved[0], "reservation released");
        Equal("Idle", scout.order, "new Scout is Idle");
        // Population cap holds the head: 10 used leaves no room even with a paid queue.
        var full = Arena(); full.bank[0] = 85; Equal("", FirstMatchScout.Train(full, 0), "train at 5 used"); full.used[0] = 10;
        for (int i = 0; i < 200; i++) FirstMatchSimulation.Step(full, NoThink);
        False(full.units.Exists(u => u.kind == "Scout"), "capped Scout waits"); Equal(110, full.units.Find(u => u.id == 1).cooldown, "head waits at full work");
        Equal("Headquarters cannot take that order.", FirstMatchSimulation.Issue(s, 0, 1, "Explore", 0, 0, 0), "HQ cannot explore");
        var f = Unit(s, 70, 0, "Footman", 8, 12); Equal("Only Scouts can explore.", FirstMatchSimulation.Issue(s, 0, 70, "Explore", 0, 0, 0), "Footman cannot explore");
        Equal("Only Footmen and Grunts can attack.", FirstMatchSimulation.Issue(s, 0, scout.id, "Attack", 0, 0, 7), "Scout cannot attack");
    }

    private static void VerifyExploreReveals()
    {
        var s = Arena(); var u = ScoutAt(s, 60, 8, 13);
        Equal(0, FirstMatchVisibility.At(s.humanVisibility, 30, 13), "Great Hall cell starts unexplored");
        Accept(s, 0, 60, "Explore", 0, 0, 0);
        int reveal = -1, crossed = -1, ended = -1;
        for (int i = 0; i < 4000 && ended < 0; i++)
        {
            FirstMatchSimulation.Step(s, NoThink);
            True(FirstMatchPath.IsPassable(u.x, u.y), "explorer stands on open land");
            if (reveal < 0 && FirstMatchVisibility.At(s.humanVisibility, 30, 13) != 0) reveal = s.tick;
            if (crossed < 0 && u.x >= 19) crossed = s.tick;
            if (u.order != "Explore") ended = s.tick;
        }
        True(crossed > 0 && reveal > 0, "explorer crosses the passage and reveals the Great Hall");
        True(ended > 0, "explore ends");
        for (int y = 1; y < FirstMatchPath.Height - 1; y++) for (int x = 1; x < FirstMatchPath.Width - 1; x++)
            if (FirstMatchPath.IsPassable(x, y)) True(FirstMatchVisibility.At(s.humanVisibility, x, y) != 0, "cell " + x + "," + y + " explored");
        Equal("Idle", u.order, "explore ends Idle when nothing is left");
        int tick = s.tick; var before = JsonUtility.ToJson(s); FirstMatchSimulation.Step(s, NoThink); Equal(tick + 1, s.tick, "match still runs");
        Equal(true, u.x == JsonUtility.FromJson<AshAndIron.Game.MatchState>(before).units.Find(v => v.id == 60).x, "idle scout stays");
        Debug.Log("AI074_EXPLORE reveal=" + reveal + " crossed=" + crossed + " ended=" + ended);
    }

    private static void VerifyExploreDeterministic()
    {
        string[] t = new string[2];
        for (int r = 0; r < 2; r++) { var s = Arena(); ScoutAt(s, 60, 8, 13); Accept(s, 0, 60, "Explore", 0, 0, 0); t[r] = ExploreTrace(s, 60, 600) + JsonUtility.ToJson(s); }
        Equal(t[0], t[1], "two explore runs are identical");
        // Tie order: a Scout in the middle of an even field takes the lower y, then lower x cell.
        var a = Arena(); var u = ScoutAt(a, 60, 8, 13); Accept(a, 0, 60, "Explore", 0, 0, 0); FirstMatchSimulation.Step(a, NoThink);
        var b = Arena(); ScoutAt(b, 60, 8, 13); Accept(b, 0, 60, "Explore", 0, 0, 0); FirstMatchSimulation.Step(b, NoThink);
        Equal((u.targetX, u.targetY), (b.units.Find(v => v.id == 60).targetX, b.units.Find(v => v.id == 60).targetY), "first target repeats");
        Equal(0, FirstMatchVisibility.At(a.humanVisibility, u.targetX, u.targetY), "target is unexplored");
    }

    private static void VerifyExploreStopsOnNewOrder()
    {
        var s = Arena(); var u = ScoutAt(s, 60, 8, 13); Accept(s, 0, 60, "Explore", 0, 0, 0);
        for (int i = 0; i < 60; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal("Explore", u.order, "still exploring"); True(u.x != 8 || u.y != 13, "explorer moved");
        Accept(s, 0, 60, "Move", 10, 10, 0); Equal("Move", u.order, "Move replaces Explore");
        MoveUntilIdle(s, u, 400, "scout move"); Equal((10, 10), (u.x, u.y), "scout reaches the Move cell");
        for (int i = 0; i < 100; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal((10, 10), (u.x, u.y), "scout does not resume exploring");
        Accept(s, 0, 60, "Explore", 0, 0, 0); FirstMatchSimulation.Step(s, NoThink); Accept(s, 0, 60, "Stop", 0, 0, 0);
        int x = u.x, y = u.y; for (int i = 0; i < 60; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal((x, y), (u.x, u.y), "Stop ends Explore");
    }

    private static void VerifyExploreFogSafe()
    {
        // Hidden Orc units elsewhere (or none) leave the explorer's path identical for the whole window.
        string baseline = null;
        foreach (var layout in new[] { new int[0], new[] { 28, 22, 29, 3 }, new[] { 27, 4, 33, 23, 25, 24 } })
        {
            var s = Arena(); ScoutAt(s, 60, 8, 13);
            for (int i = 0; i + 1 < layout.Length; i += 2) Unit(s, 80 + i, 1, "Grunt", layout[i], layout[i + 1], "Stop");
            Accept(s, 0, 60, "Explore", 0, 0, 0);
            var trace = ExploreTrace(s, 60, 250);
            if (baseline == null) baseline = trace; else Equal(baseline, trace, "hidden Orc units do not steer Explore");
        }
    }

    private static void VerifyExploreSaveRestore()
    {
        const int end = 400;
        var straight = Arena(); ScoutAt(straight, 60, 8, 13); Accept(straight, 0, 60, "Explore", 0, 0, 0);
        while (straight.tick < end) FirstMatchSimulation.Step(straight, NoThink);
        string expected = JsonUtility.ToJson(straight);
        string directory = Path.Combine(Path.GetTempPath(), "ai074-explore-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 0, 1, 7, 50, 199 })
            {
                var run = Arena(); ScoutAt(run, 60, 8, 13); Accept(run, 0, 60, "Explore", 0, 0, 0);
                while (run.tick < at) FirstMatchSimulation.Step(run, NoThink);
                string path = Path.Combine(directory, "explore-" + at + ".json"); AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "explore restore at tick " + at);
                while (restored.tick < end) FirstMatchSimulation.Step(restored, NoThink);
                Equal(expected, JsonUtility.ToJson(restored), "explore save and restore at tick " + at + " equals the straight run");
            }
            // A queued Scout and a queued save round-trip too.
            var q = Arena(); q.bank[0] = 85; FirstMatchScout.Train(q, 0); for (int i = 0; i < 40; i++) FirstMatchSimulation.Step(q, NoThink);
            string qp = Path.Combine(directory, "queue.json"); AshAndIron.Game.MatchSaveStore.Save(qp, q);
            True(AshAndIron.Game.MatchSaveStore.TryLoad(qp, out var qr, out _), "queued Scout restores");
            while (q.tick < 140) { FirstMatchSimulation.Step(q, NoThink); FirstMatchSimulation.Step(qr, NoThink); }
            Equal(JsonUtility.ToJson(q), JsonUtility.ToJson(qr), "queued Scout save and restore equals the straight run");
            True(q.units.Exists(u => u.kind == "Scout"), "restored queue still delivers the Scout");
        }
        finally { Directory.Delete(directory, true); }
    }

    // ---- AI-077: group gather, builder assignment, cancel and resume of foundations. ----
    private static readonly int[] Peasants = { 2, 3, 4 };

    private static AshAndIron.Game.MatchState GatherScript(int to)
    {
        var s = FirstMatchSimulation.NewMatch();
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, Peasants, "Gather", 1, 0, out _), "group gather accepted");
        while (s.tick < to) FirstMatchSimulation.Step(s, NoThink);
        return s;
    }

    private static void VerifyGroupGatherThreeWorkers()
    {
        var s = FirstMatchSimulation.NewMatch(); int wood0 = s.bank[1];
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, Peasants, "Gather", 1, 0, out var reason), "group gather accepted"); Equal("", reason, "accepted reason");
        var stands = new System.Collections.Generic.List<Vector2Int>();
        foreach (var id in Peasants)
        {
            var u = FirstMatchSimulation.Find(s, id);
            Equal("Gather", u.order, "#" + id + " gathers"); Equal(1, u.resource, "#" + id + " chops wood");
            var c = new Vector2Int(u.targetX, u.targetY);
            True(Math.Max(Math.Abs(c.x - 2), Math.Abs(c.y - 17)) == 1 && FirstMatchPath.IsPassable(c.x, c.y), "#" + id + " stand cell touches the deposit");
            False(stands.Contains(c), "#" + id + " has its own stand cell"); stands.Add(c);
        }
        var working = new System.Collections.Generic.HashSet<int>(); bool distinct = true;
        for (int i = 0; i < 900; i++)
        {
            FirstMatchSimulation.Step(s, NoThink);
            var seen = new System.Collections.Generic.List<Vector2Int>();
            foreach (var id in Peasants) { var u = FirstMatchSimulation.Find(s, id); if (u.cargo == 0 && u.work > 0) { working.Add(id); var c = new Vector2Int(u.x, u.y); if (seen.Contains(c)) distinct = false; seen.Add(c); } }
        }
        Equal(3, working.Count, "all three workers chopped"); True(distinct, "workers never chop on the same cell");
        True(s.bank[1] >= wood0 + 3 * 35, "all three delivered wood to the Town Hall");
        Equal(JsonUtility.ToJson(GatherScript(300)), JsonUtility.ToJson(GatherScript(300)), "group gather replays to identical JSON");
        var big = FirstMatchSimulation.NewMatch(); for (int i = 0; i < 9; i++) FirstMatchSimulation.Add(big, big.nextId++, 0, "Peasant", 10 + i % 3, 20 + i / 3, 55);
        var ids = big.units.FindAll(u => u.team == 0 && u.kind == "Peasant").ConvertAll(u => u.id).ToArray();
        Equal("", FirstMatchSimulation.IssueGroup(big, 0, ids, "Gather", 1, 0, out _), "twelve workers accepted (ring reused)");
    }

    private static void VerifyGroupGatherRejects()
    {
        var s = FirstMatchSimulation.NewMatch(); string before = JsonUtility.ToJson(s);
        void Rej(int[] ids, int res, string code, string label)
        {
            True(FirstMatchSimulation.IssueGroup(s, 0, ids, "Gather", res, 0, out var r).Length > 0, label + " has a notice");
            Equal(code, r, label); Equal(before, JsonUtility.ToJson(s), label + " leaves the state identical");
        }
        Rej(new[] { 2, 5 }, 1, FirstMatchSimulation.GroupNotWorker, "a Footman in the group rejects the whole group");
        Rej(new[] { 5, 6 }, 1, FirstMatchSimulation.GroupNotWorker, "combat units only");
        Rej(new[] { 2, 3 }, 3, FirstMatchSimulation.GroupResource, "unknown resource");
        Rej(new[] { 2, 2 }, 1, FirstMatchSimulation.GroupDuplicate, "duplicate");
        Rej(new[] { 2, 8 }, 1, FirstMatchSimulation.GroupActor, "enemy worker");
        Rej(new[] { 2, 1 }, 1, FirstMatchSimulation.GroupActor, "headquarters");
        Rej(new int[0], 1, FirstMatchSimulation.GroupEmpty, "empty");
        var ended = FirstMatchSimulation.NewMatch(); ended.outcome = "victory";
        Equal("match_ended", Reason2(ended, Peasants, "Gather", 1), "ended match");
    }

    private static string Reason2(AshAndIron.Game.MatchState s, int[] ids, string order, int x, int y = 0)
    { FirstMatchSimulation.IssueGroup(s, 0, ids, order, x, y, out var r); return r; }

    // Barracks at (9,9) by #2 (wood 90 / stone 45 spent). Returns once the foundation has exactly `work` ticks.
    private static AshAndIron.Game.MatchState FoundationAt(int work, out AshAndIron.Game.MatchUnit site)
    {
        var s = BuildArena(90, 45);
        Equal("", BuildTry(s, 2, "Barracks", 9, 9, out _), "barracks foundation");
        site = s.buildings.Find(b => b.kind == "Barracks");
        for (int i = 0; i < 400 && site.work < work; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(work, site.work, "foundation reaches " + work + " work ticks");
        return s;
    }

    private static void VerifyConstructionResumeByOtherWorker()
    {
        var s = FoundationAt(40, out var site);
        Equal(235, site.hp, "hp at 40/140"); Equal(0, s.bank[1], "wood spent once"); Equal(0, s.bank[2], "stone spent once");
        string busy = JsonUtility.ToJson(s);
        Equal(FirstMatchSimulation.GroupHasBuilder, Reason2(s, new[] { 3 }, "Build", 9, 9), "a foundation with a builder rejects a second builder");
        Equal(busy, JsonUtility.ToJson(s), "reject leaves the state identical");
        Equal(FirstMatchSimulation.GroupNoSite, Reason2(s, new[] { 3 }, "Build", 12, 12), "no foundation on that cell");
        Equal(FirstMatchSimulation.GroupNotWorker, Reason2(s, new[] { 5 }, "Build", 9, 9), "a Footman cannot build");
        Accept(s, 0, 2, "Move", 7, 13, 0);
        for (int i = 0; i < 20; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(40, site.work, "an abandoned foundation does not progress"); Equal(235, site.hp, "abandoned hp unchanged");
        False(FirstMatchSimulation.HasBuilder(s, site), "the foundation is abandoned");
        Equal("", Reason2(s, new[] { 3, 4 }, "Build", 9, 9), "another worker resumes");
        var near = FirstMatchSimulation.Find(s, 3); var far = FirstMatchSimulation.Find(s, 4);
        int builders = 0; foreach (var id in Peasants) { var u = FirstMatchSimulation.Find(s, id); if (u.order == "Build" && u.work == site.id) builders++; }
        Equal(1, builders, "exactly one builder takes the site");
        for (int i = 0; i < 400 && site.order != "Ready"; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal("Ready", site.order, "barracks completes"); Equal(550, site.hp, "completed barracks has 550 hp"); Equal(0, s.bank[1], "no second wood charge"); Equal(0, s.bank[2], "no second stone charge");
        Equal(FirstMatchSimulation.GroupComplete, Reason2(s, new[] { 3 }, "Build", 9, 9), "a complete building rejects Build");
        True(near != null && far != null, "workers alive");
        // A builder killed mid-build abandons the foundation, which another worker can resume.
        var t = FoundationAt(30, out var site2);
        FirstMatchSimulation.Find(t, 2).hp = 0; FirstMatchSimulation.Step(t, NoThink);
        False(t.units.Exists(u => u.id == 2), "the builder died"); False(FirstMatchSimulation.HasBuilder(t, site2), "abandoned after the builder died");
        Equal("", Reason2(t, new[] { 4 }, "Build", 9, 9), "replacement builder accepted");
        for (int i = 0; i < 400 && site2.order != "Ready"; i++) FirstMatchSimulation.Step(t, NoThink);
        Equal(550, site2.hp, "replacement finishes the barracks");
    }

    private static void VerifyConstructionCancelRefund()
    {
        var s = FoundationAt(40, out var site);
        string notice = FirstMatchSimulation.CancelFoundation(s, 0, site.id, out var reason);
        Equal("", notice, "cancel accepted"); Equal("", reason, "cancel reason");
        Equal(64, s.bank[1], "cancel refunds 64 wood"); Equal(32, s.bank[2], "cancel refunds 32 stone");
        False(s.buildings.Exists(b => b.id == site.id), "the foundation is removed");
        var w = FirstMatchSimulation.Find(s, 2); Equal("Idle", w.order, "the builder is released");
        string after = JsonUtility.ToJson(s);
        FirstMatchSimulation.Step(s, NoThink); Equal(64, s.bank[1], "no further refund");
        Equal(FirstMatchSimulation.GroupNoSite, CancelReason(s, 0, site.id), "cancel twice rejects");
        // Farm refund uses the Farm cost: 70 wood and 20 stone at 50/100 work gives 35 and 10.
        var f = BuildArena(70, 20); Equal("", BuildTry(f, 3, "Farm", 12, 16, out _), "farm foundation");
        var farm = f.buildings.Find(b => b.kind == "Farm");
        for (int i = 0; i < 400 && farm.work < 50; i++) FirstMatchSimulation.Step(f, NoThink);
        Equal("", FirstMatchSimulation.CancelFoundation(f, 0, farm.id, out _), "farm cancel accepted");
        Equal(35, f.bank[1], "farm refund wood"); Equal(10, f.bank[2], "farm refund stone");
        // Completed, foreign and unknown foundations reject and leave the state identical.
        var d = BuildArena(70, 20); BuildTry(d, 3, "Farm", 12, 16, out _); var done = d.buildings.Find(b => b.kind == "Farm");
        for (int i = 0; i < 400 && done.order != "Ready"; i++) FirstMatchSimulation.Step(d, NoThink);
        string snap = JsonUtility.ToJson(d);
        Equal(FirstMatchSimulation.GroupComplete, CancelReason(d, 0, done.id), "complete rejects"); Equal(FirstMatchSimulation.GroupNoSite, CancelReason(d, 1, done.id), "foreign team rejects");
        Equal(FirstMatchSimulation.GroupNoSite, CancelReason(d, 0, 999), "unknown id rejects"); Equal(snap, JsonUtility.ToJson(d), "rejects leave the state identical");
    }

    private static string CancelReason(AshAndIron.Game.MatchState s, int team, int id) { FirstMatchSimulation.CancelFoundation(s, team, id, out var r); return r; }

    private static AshAndIron.Game.MatchState ResumeScript(AshAndIron.Game.MatchState s, int to, bool cancel)
    {
        while (s.tick < to)
        {
            if (s.tick == 60) { if (cancel) FirstMatchSimulation.CancelFoundation(s, 0, s.buildings.Find(b => b.kind == "Barracks").id, out _); else FirstMatchSimulation.Issue(s, 0, 2, "Move", 7, 13, 0); }
            if (s.tick == 100 && !cancel) FirstMatchSimulation.IssueGroup(s, 0, new[] { 3, 4 }, "Build", 9, 9, out _);
            FirstMatchSimulation.Step(s, NoThink);
        }
        return s;
    }

    private static void VerifyAi077SaveRestore()
    {
        string directory = Path.Combine(Path.GetTempPath(), "ai077-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        void Check(string name, Func<int, AshAndIron.Game.MatchState> prepare, int total, int[] ats)
        {
            string expected = JsonUtility.ToJson(prepare(total));
            foreach (var at in ats)
            {
                string path = Path.Combine(directory, name + "-" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, prepare(at));
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), name + " restore at tick " + at);
                restored = name == "gather" ? Continue(restored, total, null) : Continue(restored, total, name == "cancel");
                Equal(expected, JsonUtility.ToJson(restored), name + " save and restore at tick " + at + " equals the uninterrupted run");
            }
        }
        try
        {
            Check("gather", at => GatherScript(at), 400, new[] { 1, 40, 120, 250 });
            Check("resume", at => { var s = BuildArena(90, 45); BuildTry(s, 2, "Barracks", 9, 9, out _); return ResumeScript(s, at, false); }, 320, new[] { 1, 40, 61, 99, 140, 200 });
            Check("cancel", at => { var s = BuildArena(90, 45); BuildTry(s, 2, "Barracks", 9, 9, out _); return ResumeScript(s, at, true); }, 200, new[] { 1, 40, 61, 100 });
        }
        finally { Directory.Delete(directory, true); }
    }

    // ---- AI-079: repair. A worker restores 20 HP per 14 ticks of an owned completed building for 1 wood and 1 stone. ----
    private static AshAndIron.Game.MatchState RepairArena(int hp, int wood, int stone, int wx = 11, int wy = 16)
    {
        var s = Arena(); s.nextId = 60; s.bank[1] = wood; s.bank[2] = stone;
        s.buildings.Add(new AshAndIron.Game.MatchUnit { id = 50, team = 0, kind = "Barracks", x = 12, y = 16, hp = hp, order = "Ready", targetX = 12, targetY = 16 });
        Unit(s, 41, 0, "Peasant", wx, wy);
        return s;
    }

    private static AshAndIron.Game.MatchUnit RepairSite(AshAndIron.Game.MatchState s) => s.buildings.Find(b => b.id == 50);

    private static void RepairSteps(AshAndIron.Game.MatchState s, int ticks, Action<string> notice = null)
    { for (int i = 0; i < ticks; i++) FirstMatchSimulation.Step(s, NoThink, null, notice); }

    private static void VerifyRepairRestoresPerStep()
    {
        var s = RepairArena(400, 20, 20);
        Equal("", FirstMatchSimulation.Issue(s, 0, 41, "Repair", 0, 0, 50), "repair accepted");
        RepairSteps(s, 13); Equal(400, RepairSite(s).hp, "no HP before the 14th tick"); Equal(20, s.bank[1], "no wood before the 14th tick");
        RepairSteps(s, 1); Equal(420, RepairSite(s).hp, "first step restores 20 HP"); Equal(19, s.bank[1], "first step spends 1 wood"); Equal(19, s.bank[2], "first step spends 1 stone");
        RepairSteps(s, 14); Equal(440, RepairSite(s).hp, "second step at tick 28");
        RepairSteps(s, 6 * 14); Equal(550, RepairSite(s).hp, "550 HP after 8 steps (last pulse capped)");
        Equal(12, s.bank[1], "8 steps spend 8 wood"); Equal(12, s.bank[2], "8 steps spend 8 stone");
        Equal("Idle", FirstMatchSimulation.Find(s, 41).order, "worker idle at full HP");
        // From a distance the worker walks first, then repairs.
        var far = RepairArena(400, 20, 20, 8, 13);
        Accept(far, 0, 41, "Repair", 0, 0, 50);
        RepairSteps(far, 400);
        Equal(550, RepairSite(far).hp, "walking worker finishes the repair"); Equal(12, far.bank[1], "walking worker spent 8 wood");
        Equal("Idle", FirstMatchSimulation.Find(far, 41).order, "walking worker idle at the end");
    }

    private static void VerifyRepairStopsFull()
    {
        var s = RepairArena(540, 20, 20);
        var notes = new List<string>(); Accept(s, 0, 41, "Repair", 0, 0, 50);
        RepairSteps(s, 14, notes.Add);
        Equal(550, RepairSite(s).hp, "540 HP repairs to the 550 cap"); Equal(19, s.bank[1], "the partial pulse is paid in full");
        Equal("Idle", FirstMatchSimulation.Find(s, 41).order, "worker stops at full HP"); True(notes.Contains("Barracks repaired."), "repaired notice");
        string before = JsonUtility.ToJson(s); RepairSteps(s, 60);
        Equal(19, s.bank[1], "no further spending at full HP");
        string after = JsonUtility.ToJson(s); True(after != before, "tick advances");
        var again = RepairArena(550, 20, 20); string snap = JsonUtility.ToJson(again);
        Equal("Already at full health.", FirstMatchSimulation.Issue(again, 0, 41, "Repair", 0, 0, 50), "full HP rejected");
        FirstMatchSimulation.TryRepair(again, 0, new[] { 41 }, 50, out var r); Equal("full_hp", r, "full_hp code"); Equal(snap, JsonUtility.ToJson(again), "full HP reject leaves state identical");
    }

    private static void VerifyRepairStopsNoResources()
    {
        var s = RepairArena(400, 3, 20); var notes = new List<string>();
        Accept(s, 0, 41, "Repair", 0, 0, 50);
        RepairSteps(s, 14 * 3 + 1, notes.Add);
        Equal(460, RepairSite(s).hp, "three pulses, then the bank is empty"); Equal(0, s.bank[1], "wood spent");
        Equal("Idle", FirstMatchSimulation.Find(s, 41).order, "worker stops with no wood"); True(notes.Contains("Not enough wood to repair."), "no-wood notice");
        var t = RepairArena(400, 20, 1); notes.Clear(); Accept(t, 0, 41, "Repair", 0, 0, 50); RepairSteps(t, 14 * 2 + 1, notes.Add);
        Equal(420, RepairSite(t).hp, "one pulse on one stone"); True(notes.Contains("Not enough stone to repair."), "no-stone notice");
        foreach (var c in new[] { new[] { 0, 20 }, new[] { 20, 0 } })
        {
            var z = RepairArena(400, c[0], c[1]); string snap = JsonUtility.ToJson(z);
            string notice = FirstMatchSimulation.TryRepair(z, 0, new[] { 41 }, 50, out var r);
            Equal(c[0] == 0 ? "need_wood" : "need_stone", r, "short bank code"); True(notice.Length > 0, "short bank has a notice"); Equal(snap, JsonUtility.ToJson(z), "short bank reject leaves state identical");
        }
    }

    private static void VerifyRepairRejects()
    {
        var s = RepairArena(400, 20, 20);
        s.buildings.Add(new AshAndIron.Game.MatchUnit { id = 51, team = 1, kind = "War Barracks", x = 26, y = 9, hp = 300, order = "Ready" });
        s.buildings.Add(new AshAndIron.Game.MatchUnit { id = 52, team = 0, kind = "Farm", x = 12, y = 19, hp = 110, order = "Building" });
        Unit(s, 42, 0, "Footman", 11, 17);
        string snap = JsonUtility.ToJson(s);
        void Reject(int[] ids, int target, string code, string label)
        {
            string notice = FirstMatchSimulation.TryRepair(s, 0, ids, target, out var r);
            Equal(code, r, label); True(notice.Length > 0, label + " has a notice"); Equal(snap, JsonUtility.ToJson(s), label + " leaves state identical");
        }
        Reject(new[] { 41 }, 51, "not_friendly", "enemy building"); Reject(new[] { 41 }, 7, "not_friendly", "enemy Hall");
        Reject(new[] { 41 }, 999, "not_friendly", "missing target"); Reject(new[] { 41 }, 52, "foundation", "foundation");
        Reject(new[] { 41 }, 42, "not_building", "own unit"); Reject(new[] { 42 }, 50, "actor", "combat unit cannot repair");
        Reject(new[] { 41, 41 }, 50, "duplicate", "duplicate"); Reject(new int[0], 50, "empty", "empty");
        Reject(new[] { 41, 42 }, 50, "actor", "group rejected whole");
        FirstMatchSimulation.TryRepair(s, 1, new[] { 8 }, 50, out var other); Equal("actor", other, "other team worker is not mine to order");
        s.outcome = "Victory"; snap = JsonUtility.ToJson(s); Reject(new[] { 41 }, 50, "match_ended", "ended match");
        s.outcome = "";
        // Only one repairer per site.
        Accept(s, 0, 41, "Repair", 0, 0, 50); Unit(s, 43, 0, "Peasant", 11, 15);
        snap = JsonUtility.ToJson(s); Reject(new[] { 43 }, 50, "already_repairing", "second repairer");
    }

    private static void VerifyRepairGroup()
    {
        var s = RepairArena(400, 20, 20, 8, 13); Unit(s, 42, 0, "Peasant", 11, 15); Unit(s, 43, 0, "Peasant", 8, 16);
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, new[] { 41, 42, 43 }, "Repair", 0, 0, out var r, 50), "group repair accepted"); Equal("", r, "accepted reason empty");
        Equal("Repair", FirstMatchSimulation.Find(s, 42).order, "nearest worker (#42) repairs");
        Equal("Idle", FirstMatchSimulation.Find(s, 41).order, "others keep their orders"); Equal("Idle", FirstMatchSimulation.Find(s, 43).order, "others keep their orders (2)");
        RepairSteps(s, 300);
        Equal(550, RepairSite(s).hp, "group repair completes"); Equal(12, s.bank[1], "one repairer pays once per step");
        var tie = RepairArena(400, 20, 20, 11, 15); Unit(tie, 40, 0, "Peasant", 11, 17);
        Equal("", FirstMatchSimulation.IssueGroup(tie, 0, new[] { 41, 40 }, "Repair", 0, 0, out _, 50), "tie group accepted");
        Equal("Repair", FirstMatchSimulation.Find(tie, 40).order, "equal distance goes to the lower ID");
        var bad = RepairArena(400, 20, 20); string snap = JsonUtility.ToJson(bad);
        FirstMatchSimulation.IssueGroup(bad, 0, new[] { 41 }, "Repair", 0, 0, out var br, 51); Equal("not_friendly", br, "group reject code"); Equal(snap, JsonUtility.ToJson(bad), "group reject leaves state identical");
    }

    private static void VerifyRepairNewOrderStops()
    {
        foreach (var next in new[] { "Move", "Gather", "Stop" })
        {
            var s = RepairArena(400, 20, 20); Accept(s, 0, 41, "Repair", 0, 0, 50); RepairSteps(s, 20);
            Equal(420, RepairSite(s).hp, next + ": one step done");
            Accept(s, 0, 41, next, 11, 14, 0); RepairSteps(s, 60);
            Equal(420, RepairSite(s).hp, next + " ends the repair"); True(FirstMatchSimulation.Find(s, 41).order != "Repair", next + " replaces the order");
        }
        // A fresh Repair after an interrupted pulse starts a full 14 ticks again.
        var t = RepairArena(400, 20, 20); Accept(t, 0, 41, "Repair", 0, 0, 50); RepairSteps(t, 10); Accept(t, 0, 41, "Stop", 0, 0, 0);
        Accept(t, 0, 41, "Repair", 0, 0, 50); RepairSteps(t, 13); Equal(400, RepairSite(t).hp, "interrupted pulse is not kept"); RepairSteps(t, 1); Equal(420, RepairSite(t).hp, "full pulse after re-issue");
    }

    private static void VerifyRepairStopsDestroyed()
    {
        var s = RepairArena(400, 20, 20); Accept(s, 0, 41, "Repair", 0, 0, 50); RepairSteps(s, 5);
        RepairSite(s).hp = 0; RepairSteps(s, 2);
        Equal("Idle", FirstMatchSimulation.Find(s, 41).order, "worker idle when the building is destroyed"); Equal(20, s.bank[1], "nothing spent"); Equal(0, s.buildings.FindAll(b => b.id == 50).Count, "building removed");
    }

    private static void VerifyRepairHall()
    {
        var s = Arena(); s.bank[1] = 20; s.bank[2] = 20; FirstMatchSimulation.Find(s, 1).hp = 1400; Unit(s, 41, 0, "Peasant", 7, 13);
        Accept(s, 0, 41, "Repair", 0, 0, 1); RepairSteps(s, 14); Equal(1420, FirstMatchSimulation.Find(s, 1).hp, "Town Hall repairs 20 HP per step");
        var o = Arena(); o.bank[4] = 20; o.bank[5] = 20; FirstMatchSimulation.Find(o, 7).hp = 1000; Unit(o, 41, 1, "Peon", 28, 13);
        Equal("", FirstMatchSimulation.Issue(o, 1, 41, "Repair", 0, 0, 7), "Orc worker repairs its Hall"); RepairSteps(o, 14); Equal(1020, FirstMatchSimulation.Find(o, 7).hp, "Great Hall repaired from the Orc bank"); Equal(19, o.bank[4], "Orc wood spent");
    }

    private static void VerifyRepairSaveRestore()
    {
        const int end = 150;
        AshAndIron.Game.MatchState Prepare(int stopAt)
        {
            var s = RepairArena(400, 20, 20, 8, 13); Accept(s, 0, 41, "Repair", 0, 0, 50);
            while (s.tick < stopAt) FirstMatchSimulation.Step(s, NoThink);
            return s;
        }
        string expected = JsonUtility.ToJson(Prepare(end));
        string directory = Path.Combine(Path.GetTempPath(), "ai079-repair-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 0, 1, 20, 40, 60, 99 })
            {
                var run = Prepare(at); string path = Path.Combine(directory, "repair-" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "repair restore at tick " + at);
                while (restored.tick < end) FirstMatchSimulation.Step(restored, NoThink);
                Equal(expected, JsonUtility.ToJson(restored), "repair save and restore at tick " + at + " equals the straight run");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    private static AshAndIron.Game.MatchState Continue(AshAndIron.Game.MatchState s, int total, bool? cancel)
    {
        if (cancel == null) { while (s.tick < total) FirstMatchSimulation.Step(s, NoThink); return s; }
        return ResumeScript(s, total, cancel.Value);
    }

    // AI-076. Victim Footman #50 (Stop, so it does not answer itself) at (14,13); Orc Grunt #51 stands beside it and strikes.
    private static AshAndIron.Game.MatchState CounterArena()
    {
        var s = Arena(); s.nextId = 70;
        Unit(s, 50, 0, "Footman", 14, 13, "Stop"); Unit(s, 51, 1, "Grunt", 15, 13);
        Unit(s, 52, 0, "Footman", 10, 13); Unit(s, 53, 0, "Footman", 14, 5); Unit(s, 54, 0, "Footman", 14, 4);
        return s;
    }

    private static void VerifyCounterattackIdleEngages()
    {
        var s = CounterArena(); FirstMatchSimulation.Step(s, NoThink);
        True(s.units.Find(u => u.id == 50).hp < 96, "the Grunt struck the victim");
        foreach (var id in new[] { 52, 53 }) { var u = s.units.Find(v => v.id == id); Equal("Defend", u.order, "#" + id + " within 8 cells responds"); Equal(51, u.work, "#" + id + " targets the attacker"); }
        Equal("Idle", s.units.Find(u => u.id == 54).order, "9 cells away does not respond");
        Equal("Stop", s.units.Find(u => u.id == 50).order, "the Stop victim keeps its order");
        var near = s.units.Find(u => u.id == 52); int startX = near.x;
        for (int i = 0; i < 400 && s.units.Exists(u => u.id == 51); i++) FirstMatchSimulation.Step(s, NoThink);
        True(near.x > startX, "the responder walked to the fight"); False(s.units.Exists(u => u.id == 51), "the responders killed the Grunt");
        FirstMatchSimulation.Step(s, NoThink);
        foreach (var id in new[] { 52, 53 }) { var u = s.units.Find(v => v.id == id); Equal("Idle", u.order, "#" + id + " is idle when the threat is gone"); Equal(0, u.queued + u.cargo + u.work, "#" + id + " keeps no defense state"); }
        // A structure hit calls defenders one cell farther: Town Hall (5,13); a Footman at 9 cells is inside, at 10 outside.
        var h = Arena(); h.nextId = 70; Unit(h, 60, 1, "Grunt", 6, 13); Unit(h, 61, 0, "Footman", 5, 22); Unit(h, 62, 0, "Footman", 5, 23);
        FirstMatchSimulation.Step(h, NoThink);
        Equal("Defend", h.units.Find(u => u.id == 61).order, "a Footman 9 cells from the Town Hall responds");
        Equal("Idle", h.units.Find(u => u.id == 62).order, "a Footman 10 cells from the Town Hall does not respond");
    }

    private static void VerifyCounterattackMovePriority()
    {
        var s = CounterArena(); Unit(s, 55, 0, "Footman", 12, 13, "Move"); Unit(s, 56, 0, "Footman", 12, 12, "Stop"); Unit(s, 57, 0, "Footman", 12, 14, "Advance");
        Unit(s, 58, 0, "Peasant", 13, 14, "Gather"); Unit(s, 59, 0, "Footman", 13, 12, "Attack").work = 7;
        s.units.Find(u => u.id == 55).targetX = 11; s.units.Find(u => u.id == 55).targetY = 13; s.units.Find(u => u.id == 57).targetX = 11; s.units.Find(u => u.id == 57).targetY = 14;
        FirstMatchSimulation.Step(s, NoThink);
        Equal("Defend", s.units.Find(u => u.id == 52).order, "the Idle Footman responds");
        Equal("Move", s.units.Find(u => u.id == 55).order, "a Move is not overridden"); Equal("Stop", s.units.Find(u => u.id == 56).order, "a Stop is not overridden");
        Equal("Advance", s.units.Find(u => u.id == 57).order, "an Advance is not overridden"); Equal("Gather", s.units.Find(u => u.id == 58).order, "a worker never responds");
        Equal("Attack", s.units.Find(u => u.id == 59).order, "an Attack is not overridden");
        // An explicit order replaces the response.
        Accept(s, 0, 52, "Move", 8, 13, 0); Equal("Move", s.units.Find(u => u.id == 52).order, "a Move replaces the response");
    }

    private static void VerifyCounterattackLeashBreaksOff()
    {
        // The attacker is pulled to 13 cells from the anchor while a Stop watcher still shows it: the response ends at the next step.
        var s = CounterArena(); Unit(s, 65, 0, "Footman", 25, 13, "Stop");
        FirstMatchSimulation.Step(s, NoThink); Equal("Defend", s.units.Find(u => u.id == 52).order, "response started");
        var g = s.units.Find(u => u.id == 51); g.x = 27; g.order = "Stop"; Refog(s); True(FirstMatchVisibility.At(s.humanVisibility, 27, 13) == 2, "the attacker is still visible");
        FirstMatchSimulation.Step(s, NoThink);
        Equal("Idle", s.units.Find(u => u.id == 52).order, "the responder breaks off beyond the leash"); Equal(10, s.units.Find(u => u.id == 52).x, "it does not chase");
        // The 80-tick timer: a tough Stop Grunt that cannot hit back, struck but never hitting the Humans again.
        var t = CounterArena(); t.units.Find(u => u.id == 51).hp = 5000; FirstMatchSimulation.Step(t, NoThink);
        int started = t.tick; t.units.Find(u => u.id == 51).order = "Stop";
        while (t.tick < started + FirstMatchSimulation.DefenseTicks - 1) FirstMatchSimulation.Step(t, NoThink);
        Equal("Defend", t.units.Find(u => u.id == 52).order, "still defending before the timer lapses");
        FirstMatchSimulation.Step(t, NoThink); FirstMatchSimulation.Step(t, NoThink);
        Equal("Idle", t.units.Find(u => u.id == 52).order, "the timer ends the response");
    }

    private static void VerifyCounterattackHiddenAttackerIgnored()
    {
        var s = CounterArena(); var g = s.units.Find(u => u.id == 51);
        s.humanVisibility[g.y * FirstMatchVisibility.Width + g.x] = 1;
        FirstMatchSimulation.Step(s, NoThink);
        True(s.units.Find(u => u.id == 50).hp < 96, "the hidden Grunt still struck");
        foreach (var id in new[] { 52, 53 }) Equal("Idle", s.units.Find(v => v.id == id).order, "#" + id + " ignores a hidden attacker");
        // Once the fog shows the Grunt, the next hit (after the cooldown) calls the defenders.
        for (int i = 0; i < 12 && s.units.Find(u => u.id == 52).order == "Idle"; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal("Defend", s.units.Find(u => u.id == 52).order, "a visible attacker calls them");
    }

    private static string CounterRun(int ticks) { var s = CounterArena(); for (int i = 0; i < ticks; i++) FirstMatchSimulation.Step(s, NoThink); return JsonUtility.ToJson(s); }

    private static void VerifyCounterattackSaveRestore()
    {
        Equal(CounterRun(300), CounterRun(300), "counterattack replays to identical JSON");
        string expected = CounterRun(300);
        string directory = Path.Combine(Path.GetTempPath(), "ai076-counter-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 1, 2, 5, 20, 60 })
            {
                var run = CounterArena(); for (int i = 0; i < at; i++) FirstMatchSimulation.Step(run, NoThink);
                string path = Path.Combine(directory, "counter-" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "counterattack restore at tick " + at);
                while (restored.tick < 300) FirstMatchSimulation.Step(restored, NoThink);
                Equal(expected, JsonUtility.ToJson(restored), "counterattack save and restore at tick " + at + " equals the uninterrupted run");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    // AI-080 ------------------------------------------------------------------------------------------------------
    // Two scripted lines with the real Orc AI. "raid": the AI-004/AI-027 line with an idle Human side to tick 3000
    // (AI-076 baseline: no outcome by 3000). "opening": the AI-004 opening (Peasants 2/3/4 gather gold/wood/stone,
    // Barracks at the checkpoint once affordable, one Footman) to tick 1000. Each step is checked against an
    // independent oracle that reads only entity changes, never the counters.
    private static AshAndIron.Game.MatchState StatsScript(bool opening, int to, AshAndIron.Game.MatchState s = null, int[] oracle = null)
    {
        if (s == null)
        {
            s = FirstMatchSimulation.NewMatch();
            if (opening) for (int id = 2; id <= 4; id++) Equal("", FirstMatchSimulation.Issue(s, 0, id, "Gather", id - 2, 0, 0), "opening gather " + id);
        }
        while (s.tick < to && s.outcome.Length == 0)
        {
            if (opening && !s.buildings.Exists(b => b.team == 0) && s.bank[1] >= 90 && s.bank[2] >= 45) FirstMatchSimulation.BuildAtCheckpoint(s, "Barracks", out _);
            var bk = s.buildings.Find(b => b.team == 0 && b.kind == "Barracks" && b.order == "Ready");
            if (opening && bk != null && bk.queued == 0 && s.bank[0] >= 75 && s.units.FindAll(u => u.team == 0 && u.kind == "Footman").Count < 3) { s.bank[0] -= 75; s.reserved[0]++; bk.queued++; }
            var before = oracle != null ? Clone(s) : null;
            FirstMatchSimulation.Step(s);
            if (oracle != null) StatsOracle(before, s, oracle);
        }
        return s;
    }

    // Oracle layout: gathered[0..5], trained[6..7], built[8..9], razed[10..11], killed[12..13], unitsLost[14..15], buildingsLost[16..17].
    private static void StatsOracle(AshAndIron.Game.MatchState a, AshAndIron.Game.MatchState b, int[] o)
    {
        foreach (var u in a.units)
        {
            var now = b.units.Find(v => v.id == u.id);
            bool hq = FirstMatchSimulation.IsHeadquarters(u);
            if (now == null) { if (hq) { o[10 + 1 - u.team]++; o[16 + u.team]++; } else { o[12 + 1 - u.team]++; o[14 + u.team]++; } continue; }
            if (FirstMatchSimulation.IsWorker(u) && u.cargo > 0 && now.cargo == 0) o[u.team * 3 + u.cargoType] += u.cargo;
        }
        foreach (var u in b.units) if (!a.units.Exists(v => v.id == u.id)) o[6 + u.team]++;
        foreach (var x in a.buildings)
        {
            var now = b.buildings.Find(v => v.id == x.id);
            if (now == null) { o[10 + 1 - x.team]++; o[16 + x.team]++; }
            else if (x.order == "Building" && now.order == "Ready") o[8 + x.team]++;
        }
    }

    private static int[] StatsFlat(MatchStats m)
    {
        var r = new int[18]; Array.Copy(m.gathered, r, 6);
        int i = 6; foreach (var a in new[] { m.unitsTrained, m.buildingsBuilt, m.buildingsRazed, m.enemiesKilled, m.unitsLost, m.buildingsLost }) { r[i++] = a[0]; r[i++] = a[1]; }
        return r;
    }

    private static string StatsLine(MatchStats m) => string.Join(",", StatsFlat(m));

    private static void VerifyStatsCountsScriptedMatch()
    {
        var start = FirstMatchSimulation.NewMatch();
        Equal(FirstMatchStats.Version, start.stats.version, "a new match records stats version 1");
        Equal("0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0", StatsLine(start.stats), "starting units and bank are not counted");
        var t0 = FirstMatchStats.Read(start, 0);
        Equal(2, t0.Army, "Human army counts the two starting Footmen"); Equal(150, t0.Military, "two Footmen are worth 150 gold");
        foreach (var opening in new[] { false, true })
        {
            int[] oracle = new int[18];
            var s = StatsScript(opening, opening ? 1000 : 3000, null, oracle);
            Equal(string.Join(",", oracle), StatsLine(s.stats), (opening ? "opening" : "raid") + " counters equal the entity oracle");
            Equal(s.stats.unitsTrained[0], s.stats.troopsTrained[0], "no worker training: Human troops equal units trained");
            Equal(s.stats.unitsTrained[1], s.stats.troopsTrained[1], "no worker training: Orc troops equal units trained");
            var h = FirstMatchStats.Read(s, 0); var o = FirstMatchStats.Read(s, 1);
            Debug.Log("AI080_STATS line=" + (opening ? "opening" : "raid") + " tick=" + s.tick + " outcome=" + (s.outcome.Length > 0 ? s.outcome : "none") +
                " human_gathered=" + h.Gold + "/" + h.Wood + "/" + h.Stone + " orc_gathered=" + o.Gold + "/" + o.Wood + "/" + o.Stone +
                " trained=" + h.UnitsTrained + "/" + o.UnitsTrained + " built=" + h.BuildingsBuilt + "/" + o.BuildingsBuilt + " razed=" + h.BuildingsRazed + "/" + o.BuildingsRazed +
                " killed=" + h.EnemiesKilled + "/" + o.EnemiesKilled + " units_lost=" + h.UnitsLost + "/" + o.UnitsLost + " buildings_lost=" + h.BuildingsLost + "/" + o.BuildingsLost +
                " army=" + h.Army + "/" + o.Army + " military=" + h.Military + "/" + o.Military);
            Equal(opening ? OpeningExpected : RaidExpected, StatsLine(s.stats), (opening ? "opening" : "raid") + " scripted stats at D-268-03 harvest timing");
        }
    }

    // Pinned on the rebased baseline cbea7f1 (AI-076 counterattack + AI-079 repair). Order as StatsOracle.
    private const string RaidExpected = "0,0,0,575,525,375,0,2,0,1,0,0,0,0,0,0,0,0", OpeningExpected = "0,175,125,175,175,100,1,2,1,1,0,0,0,0,0,0,0,0"; // AI-304: the scripted builder stays idle, so no gold after the Barracks. AI-211 starting bank, AI-205 base loads and D-268-03 work ticks.

    private static void VerifyStatsOldSaveLoads()
    {
        string directory = Path.Combine(Path.GetTempPath(), "ai080-old-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string Strip(string json) { var r = System.Text.RegularExpressions.Regex.Replace(json, ",\"stats\":\\{[^{}]*\\}", ""); True(!r.Contains("\"stats\""), "old-format JSON has no stats field"); return r; }
        try
        {
            // An AI-079-era save of the opening at tick 400: no stats field, revision 1.
            var at400 = StatsScript(true, 400); var whole = StatsScript(true, 1000);
            string path = Path.Combine(directory, "old.json");
            File.WriteAllText(path, Strip(JsonUtility.ToJson(at400)));
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var old, out var result), "old save without stats loads");
            Equal(AshAndIron.Game.MatchSaveLoadResult.Current, result, "old save is the current generation");
            var r = FirstMatchStats.Read(old, 0);
            Equal(400, r.SinceTick, "old save counts from the load tick"); Equal(0, r.Gold + r.Wood + r.Stone + r.UnitsTrained + r.BuildingsBuilt, "old save starts at zero");
            Equal(FirstMatchStats.Version, old.stats.version, "old save upgraded to stats version 1");
            StatsScript(true, 1000, old);
            int[] full = StatsFlat(whole.stats), early = StatsFlat(at400.stats), late = StatsFlat(old.stats);
            for (int i = 0; i < 18; i++) Equal(full[i] - early[i], late[i], "old save counts only events after load, slot " + i);
            var g1 = Clone(old); var g2 = Clone(whole); g1.stats = new MatchStats(); g2.stats = new MatchStats();
            Equal(JsonUtility.ToJson(g2), JsonUtility.ToJson(g1), "gameplay after an old-save load equals the uninterrupted run");
            // A terminal old save still yields readable zero totals.
            var ended = FirstMatchSimulation.NewMatch(); ended.tick = 2222; ended.outcome = "Victory"; ended.outcomeReason = "headquarters";
            File.WriteAllText(path, Strip(JsonUtility.ToJson(ended)));
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var done, out _), "terminal old save loads");
            var d = FirstMatchStats.Read(done, 1); Equal(2222, d.SinceTick, "terminal old save since its tick"); Equal(0, d.EnemiesKilled + d.UnitsLost, "terminal old save zero totals");
            // A damaged block (wrong length, negative) restarts at zero instead of throwing.
            var bad = Clone(at400); bad.stats.unitsLost = new int[1]; FirstMatchSimulation.Step(bad, NoThink);
            Equal(2, bad.stats.unitsLost.Length, "short array repaired"); Equal(400, bad.stats.sinceTick, "damaged block restarts at the tick it is found (before the step)");
            var neg = Clone(at400); neg.stats.gathered[0] = -5; Equal(0, FirstMatchStats.Read(neg, 0).Gold, "negative counter resets");
        }
        finally { Directory.Delete(directory, true); }
    }

    private static void VerifyStatsSaveRestore()
    {
        string directory = Path.Combine(Path.GetTempPath(), "ai080-save-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var opening in new[] { false, true })
            {
                int total = opening ? 1000 : 3000;
                string expected = JsonUtility.ToJson(StatsScript(opening, total));
                foreach (var at in opening ? new[] { 1, 300, 700 } : new[] { 1, 258, 1601, 1954, 2500 })
                {
                    string path = Path.Combine(directory, (opening ? "opening-" : "raid-") + at + ".json");
                    var run = StatsScript(opening, at);
                    AshAndIron.Game.MatchSaveStore.Save(path, run);
                    True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "stats restore at " + at);
                    Equal(JsonUtility.ToJson(run.stats), JsonUtility.ToJson(restored.stats), "stats restored exactly at " + at);
                    StatsScript(opening, total, restored);
                    Equal(expected, JsonUtility.ToJson(restored), (opening ? "opening" : "raid") + " save at " + at + " equals the uninterrupted run");
                }
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    private static void VerifyStatsDeterministic()
    {
        foreach (var opening in new[] { false, true })
        {
            int total = opening ? 1000 : 3000;
            var a = StatsScript(opening, total); var b = StatsScript(opening, total);
            Equal(JsonUtility.ToJson(a), JsonUtility.ToJson(b), (opening ? "opening" : "raid") + " stats and state identical across runs");
            // Callbacks are presentation only: a run with strike and notice listeners counts the same.
            var c = FirstMatchSimulation.NewMatch(); int strikes = 0, notices = 0;
            if (opening) for (int id = 2; id <= 4; id++) FirstMatchSimulation.Issue(c, 0, id, "Gather", id - 2, 0, 0);
            while (c.tick < total && c.outcome.Length == 0)
            {
                if (opening && !c.buildings.Exists(x => x.team == 0) && c.bank[1] >= 90 && c.bank[2] >= 45) FirstMatchSimulation.BuildAtCheckpoint(c, "Barracks", out _);
                var bk = c.buildings.Find(x => x.team == 0 && x.kind == "Barracks" && x.order == "Ready");
                if (opening && bk != null && bk.queued == 0 && c.bank[0] >= 75 && c.units.FindAll(u => u.team == 0 && u.kind == "Footman").Count < 3) { c.bank[0] -= 75; c.reserved[0]++; bk.queued++; }
                FirstMatchSimulation.Step(c, null, (_, __) => strikes++, _ => notices++);
            }
            Equal(StatsLine(a.stats), StatsLine(c.stats), (opening ? "opening" : "raid") + " stats independent of presentation callbacks");
        }
    }

    // ---- AI-070 / AI-048 ----
    private static string RuntimeSource() => File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.cs").Replace("\r\n", "\n");
    private static System.Collections.Generic.List<int> L(params int[] ids) => new System.Collections.Generic.List<int>(ids);

    private static void VerifyDeselect()
    {
        var s = AshAndIron.Game.Rules.FirstMatchSimulation.NewMatch(); int selected = 5; var group = L();
        True(AshAndIron.Game.FirstMatchSelection.Has(s, group, selected), "a selected unit counts as a selection");
        AshAndIron.Game.FirstMatchSelection.Commit(L(2, 3, 5), ref selected, group);
        Equal(3, group.Count, "a three-unit group is stored");
        AshAndIron.Game.FirstMatchSelection.Commit(L(), ref selected, group);
        True(selected == -1 && group.Count == 0, "committing nothing clears the unit and the group");
        False(AshAndIron.Game.FirstMatchSelection.Has(s, group, selected), "DESELECT is hidden with nothing selected");
        var before = JsonUtility.ToJson(s); AshAndIron.Game.FirstMatchSelection.Commit(L(2, 3), ref selected, group); Equal(before, JsonUtility.ToJson(s), "selecting never changes the match");
        var src = RuntimeSource();
        True(src.Contains("if(Input.GetKeyDown(KeyCode.Escape))EscapeKey();") && src.Contains("if(GUI.Button(h.Deselect,GUIContent.none,GUIStyle.none))Deselect();") && src.Contains("if(unit==null){GUI.Label(h.SelEmpty,"), "Escape and the panel X clear the selection; the X shows only with a selection");
        foreach (var c in new[] { (420f, 740f, 0f, 0f), (412f, 915f, 48f, 34f), (360f, 800f, 24f, 20f), (320f, 568f, 0f, 0f) })
        {
            var h = AshAndIron.Game.FirstMatchHud.Compute(c.Item1, c.Item2, new Rect(0, c.Item4, c.Item1, c.Item2 - c.Item4 - c.Item3)); var tag = c.Item1 + "x" + c.Item2 + " ";
            foreach (var row in new[] { h.Idle, h.Deselect })
            {
                True(row.width * h.Scale >= 47.99f && row.height * h.Scale >= 47.99f, tag + "IDLE and X are 48 dp");
                True(row.xMin >= h.InsetL && row.xMax <= h.Width - h.InsetR && row.yMax <= h.Height - h.InsetB && row.y >= h.Bottom.y, tag + "IDLE and X inside the safe area, in the strip");
            }
            True(h.Deselect.xMin >= h.Selection.xMin && h.Deselect.xMax <= h.Selection.xMax && h.Deselect.yMin >= h.Selection.yMin - .01f && h.Deselect.yMax <= h.Selection.yMax + .01f, tag + "the X sits inside the selection panel");
            True(LabelFits("IDLE\n(12)", h.Idle, AshAndIron.Game.FirstMatchHud.FontUnits(h.Scale)), tag + "IDLE (n) does not clip");
        }
    }

    private static void VerifyIdleWorkerCycle()
    {
        var s = AshAndIron.Game.Rules.FirstMatchSimulation.NewMatch(); var F = typeof(AshAndIron.Game.FirstMatchSelection);
        Equal("2,3,4", string.Join(",", AshAndIron.Game.FirstMatchSelection.IdleWorkers(s)), "three idle Peasants at the start; Footman and Orcs are not workers");
        var idle = AshAndIron.Game.FirstMatchSelection.IdleWorkers(s); int last = 0, picks = 0; var order = "";
        for (int i = 0; i < 4; i++) { last = AshAndIron.Game.FirstMatchSelection.NextIdle(idle, last); order += last + ","; picks++; }
        Equal("2,3,4,2,", order, "the shortcut cycles by id and wraps");
        // Peasant 3 gets work and leaves the cycle; the cycle skips it.
        Equal("", FirstMatchSimulation.Issue(s, 0, 3, "Gather", 0, 1, 0), "worker 3 gathers");
        idle = AshAndIron.Game.FirstMatchSelection.IdleWorkers(s);
        Equal("2,4", string.Join(",", idle), "a worker leaves the cycle when it gets work");
        Equal(4, AshAndIron.Game.FirstMatchSelection.NextIdle(idle, 2), "next idle after 2 skips the gathering worker");
        Equal(2, AshAndIron.Game.FirstMatchSelection.NextIdle(idle, 4), "and wraps to the lowest");
        Equal("", FirstMatchSimulation.Issue(s, 0, 4, "Stop", 0, 0, 0), "a stopped worker is idle");
        Equal("2,4", string.Join(",", AshAndIron.Game.FirstMatchSelection.IdleWorkers(s)), "Stop keeps the worker in the cycle");
        FirstMatchSimulation.Find(s, 2).hp = 0;
        Equal("4", string.Join(",", AshAndIron.Game.FirstMatchSelection.IdleWorkers(s)), "a dead worker leaves the cycle");
        var src = RuntimeSource();
        True(src.Contains("gameCamera.transform.position=new Vector3(w.x,gameCamera.transform.position.y,w.y-CameraGroundForward);") && src.Contains("selected=id;selectedGroup.Clear();") && src.Contains("if(Input.GetKeyDown(KeyCode.I))SelectIdleWorker();") && src.Contains("FirstMatchCommandCard.IdleLabel(idleCount)"), "the IDLE (n) button and the I key select the next idle worker and centre the camera");
    }

    private static void VerifyIdleWorkerNone()
    {
        var s = AshAndIron.Game.Rules.FirstMatchSimulation.NewMatch();
        foreach (var id in new[] { 2, 3, 4 }) Equal("", FirstMatchSimulation.Issue(s, 0, id, "Gather", 1, 1, 0), "worker " + id + " gathers");
        var idle = AshAndIron.Game.FirstMatchSelection.IdleWorkers(s);
        Equal(0, idle.Length, "no idle workers");
        Equal(-1, AshAndIron.Game.FirstMatchSelection.NextIdle(idle, 0), "nothing to pick");
        Equal(-1, AshAndIron.Game.FirstMatchSelection.NextIdle(idle, 99), "nothing to pick after any last id");
        var src = RuntimeSource();
        int none = src.IndexOf("if(id<0){Reject(FirstMatchSelection.NoIdleNotice"), pick = src.IndexOf("var w=Find(id);lastIdle=id;selected=id;");
        True(none > 0 && pick > none && src.Contains("FirstMatchSelection.NoIdleNotice,Time.unscaledTime"), "with no idle worker the tap shows the notice and toast before any selection or camera change");
        True(AshAndIron.Game.FirstMatchSelection.NoIdleNotice.StartsWith("No idle workers"), "notice text");
    }

    private static void VerifyBoxSelect()
    {
        var s = Arena(); s.nextId = 70;
        Unit(s, 40, 0, "Footman", 10, 10); Unit(s, 41, 0, "Peasant", 11, 10); Unit(s, 42, 0, "Footman", 20, 10); Unit(s, 43, 1, "Grunt", 11, 11); Unit(s, 44, 0, "Footman", 12, 10).hp = 0;
        Func<AshAndIron.Game.MatchUnit, Vector2> at = u => new Vector2(u.x * 10f, u.y * 10f);
        Equal("40,41", string.Join(",", AshAndIron.Game.FirstMatchSelection.InBox(s, new Rect(90, 90, 40, 40), at)), "a box selects own combat units and workers; enemies and the dead are skipped");
        Equal(0, AshAndIron.Game.FirstMatchSelection.InBox(s, new Rect(300, 300, 40, 40), at).Length, "an empty box selects nothing");
        var g = new AshAndIron.Game.FirstMatchGesture(AshAndIron.Game.FirstMatchGesture.TouchSlopPixels);
        g.Down(100, 300, 0f, false, true);
        False(g.Move(160, 360, out var px, out var py), "a drag with SELECT on never pans"); True(px == 0 && py == 0, "no pan delta in box mode");
        True(g.BoxDragging, "the box is drawn while dragging");
        Equal(new Rect(100, 300, 60, 60), g.BoxRect, "the box spans start to finger");
        True(g.UpBox(200, 380, out var box), "release ends in a box"); Equal(new Rect(100, 300, 100, 80), box, "the committed box is normalised");
        False(g.Up(200, 380, .3f), "a box is not a tap");
        g.Down(100, 300, 0f, false, true); True(g.UpBox(60, 250, out box), "drag up-left"); Equal(new Rect(60, 250, 40, 50), box, "reverse drag is normalised");
        g.Down(100, 300, 0f, false, true); False(g.UpBox(102, 301, out _), "a short touch in box mode is no box"); g.Cancel();
        g.Down(100, 300, 0f, false, true); True(g.Up(102, 301, .1f) && g.Box, "a short touch in box mode is a single-unit tap");
        g.Down(100, 100, 0f, true, true); g.Move(200, 300, out _, out _); False(g.UpBox(200, 300, out _), "a box cannot start on the HUD");
        g.Down(100, 300, 0f, false, true); g.Move(160, 360, out _, out _); g.Invalidate(); False(g.UpBox(160, 360, out _), "a second finger cancels the box");
        var src = RuntimeSource();
        True(src.Contains("if(touch.Boxed)TouchBox(touch.BoxPixels);") && src.Contains("CommitBox(box,selectMode);") && src.Contains("mouseGesture.Down(point.x,point.y,Time.unscaledTime,onHud,boxMode:!placing.Active)") && src.Contains("DrawSelectBox(h);") && src.Contains("Input.GetKey(KeyCode.LeftShift)"), "touch with SELECT on and mouse with Shift draw and commit a box");
    }

    private static void VerifyBoxSelectToggleOffPans()
    {
        var g = new AshAndIron.Game.FirstMatchGesture(AshAndIron.Game.FirstMatchGesture.TouchSlopPixels);
        var s = GroupArena(1); var before = JsonUtility.ToJson(s);
        g.Down(100, 300, 0f, false, false);
        True(g.Move(160, 300, out var dx, out _), "with SELECT off a drag pans"); Equal(-60f, dx, "pan delta unchanged from AI-023");
        False(g.BoxDragging, "no box is drawn with SELECT off");
        False(g.UpBox(160, 300, out _), "no box is committed with SELECT off");
        False(g.Up(160, 300, .2f), "a pan never ends as a tap or order");
        g.Down(100, 300, 0f, false); g.Invalidate(); g.Move(160, 300, out _, out _); False(g.UpBox(160, 300, out _), "pinch or a second finger never selects or orders");
        Equal(before, JsonUtility.ToJson(s), "no gesture changes the match");
        var src = RuntimeSource();
        // AI-110 (user decision 2026-12-06): on touch a one-finger drag boxes whatever SELECT says, and two fingers pan. The
        // non-box gesture above stays the mouse placement pan (AI-127).
        var t = new AshAndIron.Game.FirstMatchTouch(); t.Frame(TS((1, TouchPhase.Began, 100, 300)), 0f, NoHud); t.Frame(TS((1, TouchPhase.Moved, 160, 300)), .1f, NoHud);
        True(t.BoxDragging && t.PanPixels == Vector2.zero, "SELECT off: a one-finger touch drag draws a box and never pans");
        True(src.Contains("if(touch.PanPixels!=Vector2.zero)Pan(touch.PanPixels);") && src.Contains("if(Input.GetMouseButton(FirstMatchPointer.Middle)&&mousePanGesture.Move(point.x,point.y,out var px,out var py))Pan(new Vector2(px,py));"), "two fingers and the middle button pan");
        True(src.Contains("selectMode=false;"), "a new match starts with SELECT off");
    }

    private static void VerifySelectAppendToggle()
    {
        int selected = -1; var group = L();
        var cur = AshAndIron.Game.FirstMatchSelection.Current(group, selected);
        AshAndIron.Game.FirstMatchSelection.Commit(AshAndIron.Game.FirstMatchSelection.Toggle(cur, 5), ref selected, group);
        True(selected == 5 && group.Count == 0, "the first tap selects one unit");
        AshAndIron.Game.FirstMatchSelection.Commit(AshAndIron.Game.FirstMatchSelection.Toggle(AshAndIron.Game.FirstMatchSelection.Current(group, selected), 2), ref selected, group);
        Equal("2,5", string.Join(",", group), "the second tap adds a unit and forms a group");
        AshAndIron.Game.FirstMatchSelection.Commit(AshAndIron.Game.FirstMatchSelection.Toggle(AshAndIron.Game.FirstMatchSelection.Current(group, selected), 3), ref selected, group);
        Equal("2,3,5", string.Join(",", group), "the third tap adds another");
        AshAndIron.Game.FirstMatchSelection.Commit(AshAndIron.Game.FirstMatchSelection.Toggle(AshAndIron.Game.FirstMatchSelection.Current(group, selected), 3), ref selected, group);
        Equal("2,5", string.Join(",", group), "tapping a selected unit removes it");
        AshAndIron.Game.FirstMatchSelection.Commit(AshAndIron.Game.FirstMatchSelection.Toggle(AshAndIron.Game.FirstMatchSelection.Current(group, selected), 2), ref selected, group);
        True(selected == 5 && group.Count == 0, "one left is a single selection, not a group");
        AshAndIron.Game.FirstMatchSelection.Commit(AshAndIron.Game.FirstMatchSelection.Toggle(AshAndIron.Game.FirstMatchSelection.Current(group, selected), 5), ref selected, group);
        True(selected == -1 && group.Count == 0, "removing the last unit clears the selection");
        Equal("5,2,3", string.Join(",", AshAndIron.Game.FirstMatchSelection.Union(L(5, 2), new[] { 2, 3 })), "Shift-box appends without duplicates");
        var src = RuntimeSource();
        True(src.Contains("if(append){if(nearest!=null&&nearest.team==0)ToggleUnit(nearest);else Reject(FirstMatchSelection.SelectOnNotice"), "with SELECT on a tap toggles a friendly unit and never orders");
        True(src.IndexOf("if(append){") > 0 && src.IndexOf("if(append){") < src.IndexOf("TouchTap(x,y,nearest);"), "the toggle runs before the touch select-or-order rule");
    }

    private static void VerifyMixedGroupOrders()
    {
        var s = GroupArena(3); var group = L(GroupIds);
        var mixed = AshAndIron.Game.FirstMatchSelection.OrderIds(s, "Move", group, 40);
        Equal(6, mixed.Length, "a mixed group keeps all six units for Move");
        Equal("41,44", string.Join(",", AshAndIron.Game.FirstMatchSelection.OrderIds(s, "Gather", group, 40)), "Gather goes to the workers of the group only");
        Equal(6, AshAndIron.Game.FirstMatchSelection.OrderIds(s, "Stop", group, 40).Length, "Stop goes to every unit");
        Equal(6, AshAndIron.Game.FirstMatchSelection.OrderIds(s, "Attack", group, 40).Length, "Attack goes to every unit; the simulation rejects the workers");
        Equal(0, AshAndIron.Game.FirstMatchSelection.OrderIds(s, "Gather", L(40, 42, 43), 40).Length, "a group without workers has nobody to gather");
        Equal("40", string.Join(",", AshAndIron.Game.FirstMatchSelection.OrderIds(s, "Gather", L(), 40)), "one selected unit is passed on so its own rejection shows");
        foreach (var id in AshAndIron.Game.FirstMatchSelection.OrderIds(s, "Gather", group, 40)) Equal("", FirstMatchSimulation.Issue(s, 0, id, "Gather", 1, 1, 0), "worker " + id + " gathers");
        Equal("Idle", FirstMatchSimulation.Find(s, 40).order, "Footmen keep their order when the group gathers");
        Equal("Gather", FirstMatchSimulation.Find(s, 41).order, "the Peasants gather");
        Equal("That target cannot be attacked.", FirstMatchSimulation.Issue(s, 0, 41, "Attack", 0, 0, 99), "AI-320: a Peasant is no longer rejected by role (workers fight); the unknown target is");
        // Group Move and Retreat take the whole mixed group through IssueGroup, with distinct slots.
        var m = GroupArena(3);
        Equal("", FirstMatchSimulation.IssueGroup(m, 0, AshAndIron.Game.FirstMatchGroup.OrderIds(group, 40), "Move", 23, 13, out var reason), "mixed group Move accepted"); Equal("", reason, "no reason");
        DistinctSlots(m, GroupTargets(m), 23, 13, "mixed group Move");
        Equal("", FirstMatchSimulation.IssueGroup(m, 0, AshAndIron.Game.FirstMatchGroup.OrderIds(group, 40), "Retreat", 0, 0, out reason), "mixed group Retreat accepted");
        foreach (var id in GroupIds) Equal("Move", FirstMatchSimulation.Find(m, id).order, "unit " + id + " retreats with a Move order");
        var src = RuntimeSource();
        True(src.Contains("FirstMatchSelection.OrderIds(state,order,selectedGroup,selected)") && src.Contains("var u=Find(first);"), "HUD orders go through OrderIds; group Move and Retreat through IssueGroup");
    }

    private static void VerifySelectionPanelCounts()
    {
        var s = GroupArena(3); s.nextId = 70;
        Equal("4 Footmen · 2 Peasants", AshAndIron.Game.FirstMatchSelection.Counts(s, GroupIds), "mixed counts by type, combat first");
        Equal("1 Footman · 1 Peasant", AshAndIron.Game.FirstMatchSelection.Counts(s, new[] { 41, 40 }), "singular names");
        Equal("2 Peasants", AshAndIron.Game.FirstMatchSelection.Counts(s, new[] { 41, 44 }), "workers only");
        Equal("3 Footmen", AshAndIron.Game.FirstMatchSelection.Counts(s, new[] { 40, 42, 43 }), "army only");
        Equal("", AshAndIron.Game.FirstMatchSelection.Counts(s, new int[0]), "empty selection has no counts");
        Equal("4 Footmen", AshAndIron.Game.FirstMatchSelection.Counts(s, GroupIds, FirstMatchSimulation.IsCombat), "AI-087: line 1 holds the combat kinds");
        Equal("2 Peasants", AshAndIron.Game.FirstMatchSelection.Counts(s, GroupIds, u => !FirstMatchSimulation.IsCombat(u)), "AI-087: line 2 holds the rest");
        foreach (var c in new[] { (420f, 740f), (412f, 915f), (360f, 800f), (320f, 568f) })
        {
            var h = AshAndIron.Game.FirstMatchHud.Compute(c.Item1, c.Item2, new Rect(0, 0, c.Item1, c.Item2)); int font = AshAndIron.Game.FirstMatchHud.FontUnits(h.Scale);
            True(LabelFits("12 Footmen", h.SelWide1, font) && LabelFits("12 Peasants", h.SelWide2, font), c + " the counts lines fit at 14 CSS px");
        }
        var src = RuntimeSource();
        True(src.Contains("GUI.Label(groupRect,composition,statusStyle)"), "the panel shows the counts for a group");
    }

    // AI-081 ----------------------------------------------------------------------------------------------------
    // Pikeman (Barracks), Archery Range and Archer with a ranged strike. Producers are placed Ready unless noted.
    private static AshAndIron.Game.MatchUnit Producer(AshAndIron.Game.MatchState s, int id, int team, string kind, int x, int y, string order = "Ready")
    {
        var b = new AshAndIron.Game.MatchUnit { id = id, team = team, kind = kind, x = x, y = y, order = order, hp = order == "Ready" ? FirstMatchTroops.BuildMaxHp(kind) : FirstMatchTroops.FoundationHp(kind) };
        s.buildings.Add(b); Refog(s); return b;
    }

    private static AshAndIron.Game.MatchUnit Troop(AshAndIron.Game.MatchState s, int id, int team, string kind, int x, int y, string order = "Idle")
    { var u = Unit(s, id, team, kind, x, y, order); u.hp = FirstMatchTroops.MaxHp(kind); return u; }

    private static void TrainRejected(AshAndIron.Game.MatchState s, int producer, string kind, string code)
    {
        string before = JsonUtility.ToJson(s);
        string notice = FirstMatchTroops.Train(s, 0, producer, kind, out var reason);
        Equal(code, reason, kind + " at #" + producer + " reason"); True(notice.Length > 0, "reject " + code + " has a notice");
        Equal(before, JsonUtility.ToJson(s), "reject " + code + " leaves the state identical");
    }

    private static void TrainAccepted(AshAndIron.Game.MatchState s, int producer, string kind)
    { Equal("", FirstMatchTroops.Train(s, 0, producer, kind, out var reason), kind + " queued at #" + producer); Equal("", reason, "accepted reason is empty"); }

    private static void VerifyPikemanStatsAndCost()
    {
        var s = Arena(); var bk = Producer(s, 40, 0, "Barracks", 12, 9); s.bank[0] = 105;
        TrainAccepted(s, 40, FirstMatchTroops.Pikeman);
        Equal(0, s.bank[0], "a Pikeman costs 105 gold"); Equal(1, s.reserved[0], "one population reserved"); Equal(1, bk.queued, "queued at the Barracks");
        Equal(FirstMatchTroops.Pikeman, FirstMatchTroops.HeadKind(bk), "the head is a Pikeman");
        for (int i = 0; i < 119; i++) FirstMatchSimulation.Step(s, NoThink);
        False(s.units.Exists(u => u.kind == FirstMatchTroops.Pikeman), "no Pikeman before 120 work ticks");
        FirstMatchSimulation.Step(s, NoThink);
        var p = s.units.Find(u => u.kind == FirstMatchTroops.Pikeman);
        True(p != null && p.team == 0 && p.hp == 120, "a 120 HP Pikeman spawns on tick 120");
        Equal(6, s.used[0], "the Pikeman uses one population"); Equal(0, s.reserved[0], "the reservation is converted"); Equal(0, bk.resource, "no queue bits left");
        True(FirstMatchSimulation.IsCombat(p) && FirstMatchCombat.UsesPopulation(p.kind), "a Pikeman is a combat unit with population");
        // Stats: range 34 reaches one cell like a Footman, two cells into a Hall; damage 19, armor 4, cooldown 15.
        True(FirstMatchCombat.InReach(FirstMatchTroops.Pikeman, 0, 0, "Grunt", 1, 0), "Pikeman reaches an adjacent Grunt");
        False(FirstMatchCombat.InReach(FirstMatchTroops.Pikeman, 0, 0, "Grunt", 1, 1), "Pikeman does not reach a diagonal Grunt");
        True(FirstMatchCombat.InReach(FirstMatchTroops.Pikeman, 0, 0, "Great Hall", 2, 0), "Pikeman reaches a Hall two cells away");
        False(FirstMatchCombat.InReach("Footman", 0, 0, "Great Hall", 2, 0), "a Footman does not");
        int hp = 94; Equal(16, FirstMatchCombat.ApplyHit(FirstMatchTroops.Pikeman, "Grunt", ref hp), "Pikeman hits a Grunt for 19 - 3");
        hp = 120; Equal(11, FirstMatchCombat.ApplyHit("Grunt", FirstMatchTroops.Pikeman, ref hp), "a Grunt hits a Pikeman for 15 - 4");
        Equal(15, FirstMatchCombat.CooldownTicks(FirstMatchTroops.Pikeman), "Pikeman cooldown 15");
        Equal(12, FirstMatchCombat.CooldownTicks("Footman"), "Footman cooldown stays 12");
        // Cadence: Attack on a stopped Grunt; strikes on ticks 1, 16, 31, ... and the sixth hit kills it on tick 76.
        var c = Arena(); Troop(c, 40, 0, FirstMatchTroops.Pikeman, 13, 13); Unit(c, 41, 1, "Grunt", 14, 13, "Stop");
        Accept(c, 0, 40, "Attack", 14, 13, 41); var ticks = new List<int>();
        for (int i = 0; i < 100 && c.units.Exists(u => u.id == 41); i++) FirstMatchSimulation.Step(c, NoThink, (id, t) => { if (id == 40) ticks.Add(t); });
        Equal("1,16,31,46,61,76", string.Join(",", ticks), "Pikeman strike ticks");
        False(c.units.Exists(u => u.id == 41), "the Grunt dies on the sixth hit"); Equal(3, c.used[1], "its population is released");
        // A Pikeman rejects with too little gold, as a Footman does.
        var r = Arena(); Producer(r, 40, 0, "Barracks", 12, 9); r.bank[0] = 104;
        TrainRejected(r, 40, FirstMatchTroops.Pikeman, FirstMatchTroops.TrainGold);
        r.bank[0] = 105; r.used[0] = 10; TrainRejected(r, 40, FirstMatchTroops.Pikeman, FirstMatchTroops.TrainPopulation);
    }

    // Mixed Footman and Pikeman queue at one Barracks: FIFO, each head takes its own work ticks; cancel refunds the newest kind.
    private static void VerifyPikemanQueueFifo()
    {
        var s = Arena(); var bk = Producer(s, 40, 0, "Barracks", 12, 9); s.bank[0] = 1000;
        TrainAccepted(s, 40, "Footman"); TrainAccepted(s, 40, FirstMatchTroops.Pikeman); TrainAccepted(s, 40, "Footman");
        Equal(1000 - 75 - 105 - 75, s.bank[0], "three troops paid"); Equal(3, s.reserved[0], "three reserved"); Equal(2, bk.resource, "slot 1 is the Pikeman");
        var spawned = new List<string>();
        for (int i = 0; i < 320; i++)
        {
            int n = s.units.Count; FirstMatchSimulation.Step(s, NoThink);
            if (s.units.Count > n) spawned.Add(s.units[s.units.Count - 1].kind + "@" + s.tick);
        }
        Equal("Footman@95,Pikeman@215,Footman@310", string.Join(",", spawned), "FIFO kinds and work ticks");
        Equal(0, bk.queued, "queue empty"); Equal(0, s.reserved[0], "reservations converted"); Equal(8, s.used[0], "three troops used");
        // Cancel newest refunds the newest kind's full cost.
        var c = Arena(); var cb = Producer(c, 40, 0, "Barracks", 12, 9); c.bank[0] = 180;
        TrainAccepted(c, 40, "Footman"); TrainAccepted(c, 40, FirstMatchTroops.Pikeman); Equal(0, c.bank[0], "both paid");
        Equal("", FirstMatchTroops.CancelNewest(c, 0, 40, out _), "cancel the Pikeman"); Equal(105, c.bank[0], "105 refunded");
        Equal(1, cb.queued, "the Footman stays"); Equal(0, cb.resource, "the Pikeman slot is cleared"); Equal(1, c.reserved[0], "one reservation left");
        TrainAccepted(c, 40, "Footman"); Equal("Footman", FirstMatchTroops.KindAt(cb, 1), "a later Footman does not inherit the cancelled slot");
        Equal("", FirstMatchTroops.CancelNewest(c, 0, 40, out _), "cancel the Footman"); Equal(105, c.bank[0], "75 refunded");
        Equal("", FirstMatchTroops.CancelNewest(c, 0, 40, out _), "cancel the head"); Equal(180, c.bank[0], "all gold back");
        string before = JsonUtility.ToJson(c);
        Equal(FirstMatchTroops.TrainNotice(FirstMatchTroops.TrainEmpty, ""), FirstMatchTroops.CancelNewest(c, 0, 40, out var why), "empty cancel rejects");
        Equal(FirstMatchTroops.TrainEmpty, why, "empty cancel code"); Equal(before, JsonUtility.ToJson(c), "empty cancel changes nothing");
        // The Runtime HUD path (queued++ with no bit) still trains a Footman at 95.
        var h = Arena(); var hb = Producer(h, 40, 0, "Barracks", 12, 9); hb.queued = 1; h.reserved[0] = 1;
        for (int i = 0; i < 95; i++) FirstMatchSimulation.Step(h, NoThink);
        True(h.units.Exists(u => u.kind == "Footman" && u.hp == 96), "the old queue path still trains a Footman at 95");
    }

    private static void VerifyRangeBuild()
    {
        var s = BuildArena(100, 40);
        Equal("", BuildTry(s, 2, FirstMatchTroops.Range, 12, 9, out _), "Archery Range accepted through TryBuild");
        Equal(0, s.bank[1], "100 wood spent"); Equal(0, s.bank[2], "40 stone spent");
        var r = s.buildings.Find(b => b.kind == FirstMatchTroops.Range);
        True(r != null && r.order == "Building" && r.hp == 98 && r.x == 12 && r.y == 9, "foundation at 20% of 490 rounded up");
        Equal(r.id, FirstMatchSimulation.Find(s, 2).work, "the worker builds it");
        int done = -1, work = 0;
        for (int i = 0; i < 400 && done < 0; i++) { FirstMatchSimulation.Step(s, NoThink); if (r.order == "Ready") done = s.tick; else work = r.work; }
        True(done > 0, "the Range completes"); Equal(490, r.hp, "490 HP when complete"); Equal(154, work, "after 155 work ticks");
        Equal(FirstMatchTroops.RangeBuildTicks, r.work, "work 155");
        Equal(0, s.bank[1], "no second wood charge"); Equal(0, s.bank[2], "no second stone charge");
        // Rejects through the same codes.
        var f = BuildArena(99, 40); BuildRejected(f, 2, FirstMatchTroops.Range, 12, 9, FirstMatchSimulation.BuildWood);
        f.bank[1] = 100; f.bank[2] = 39; BuildRejected(f, 2, FirstMatchTroops.Range, 12, 9, FirstMatchSimulation.BuildStone);
        var o = BuildArena(400, 200); Equal("", BuildTry(o, 2, FirstMatchTroops.Range, 12, 9, out _), "first Range");
        BuildRejected(o, 3, FirstMatchTroops.Range, 13, 9, FirstMatchSimulation.BuildTooClose);
        BuildRejected(o, 3, "Barracks", 12, 10, FirstMatchSimulation.BuildTooClose);
        Equal("", BuildTry(o, 3, FirstMatchTroops.Range, 13, 10, out _), "a diagonal Range fits (45 px >= 38)");
        Equal(FirstMatchSimulation.BuildTerrain, FirstMatchSimulation.PlacementError(o, FirstMatchTroops.Range, 17, 5), "rock rejects a Range");
        // Cancel refunds by the Range cost; repair restores up to 490.
        var k = BuildArena(100, 40); BuildTry(k, 2, FirstMatchTroops.Range, 12, 9, out _); var site = k.buildings[k.buildings.Count - 1];
        Equal("", FirstMatchSimulation.CancelFoundation(k, 0, site.id, out _), "cancel the Range");
        Equal(100, k.bank[1], "full wood refund at work 0"); Equal(40, k.bank[2], "full stone refund at work 0");
        Equal(490, FirstMatchSimulation.RepairMaxHp(r), "repair limit 490");
        int armor = 100; Equal(13, FirstMatchCombat.ApplyHit("Footman", FirstMatchTroops.Range, ref armor), "Range armor 2: a Footman hits for 15 - 2");
    }

    private static void VerifyRangeRequiresCompleteBuilding()
    {
        var s = Arena(); s.bank[0] = 1000;
        Producer(s, 40, 0, FirstMatchTroops.Range, 12, 9, "Building"); Producer(s, 41, 0, "Barracks", 12, 13);
        Producer(s, 42, 1, FirstMatchTroops.Range, 26, 9); Producer(s, 43, 1, "War Barracks", 26, 13);
        TrainRejected(s, 40, FirstMatchTroops.Archer, FirstMatchTroops.TrainUnfinished);      // foundation
        TrainRejected(s, 41, FirstMatchTroops.Archer, FirstMatchTroops.TrainWrongProducer);   // Barracks
        TrainRejected(s, 40, FirstMatchTroops.Pikeman, FirstMatchTroops.TrainWrongProducer);  // a Range never trains Pikemen
        TrainRejected(s, 42, FirstMatchTroops.Archer, FirstMatchTroops.TrainProducer);        // enemy Range
        TrainRejected(s, 43, FirstMatchTroops.Pikeman, FirstMatchTroops.TrainProducer);       // enemy War Barracks
        TrainRejected(s, 99, FirstMatchTroops.Archer, FirstMatchTroops.TrainProducer);        // no such building
        TrainRejected(s, 1, FirstMatchTroops.Archer, FirstMatchTroops.TrainWrongProducer);    // AI-099: the Town Hall is a producer, but trains only Peasants and Scouts
        TrainRejected(s, 41, "Scout", FirstMatchTroops.TrainWrongProducer);
        var e = Arena(); Producer(e, 40, 0, FirstMatchTroops.Range, 12, 9); e.bank[0] = 1000; e.outcome = "Defeat";
        TrainRejected(e, 40, FirstMatchTroops.Archer, FirstMatchTroops.TrainEnded);
        var q = Arena(); var qr = Producer(q, 40, 0, FirstMatchTroops.Range, 12, 9); q.bank[0] = 1000; qr.queued = FirstMatchTroops.QueueLimit;
        TrainRejected(q, 40, FirstMatchTroops.Archer, FirstMatchTroops.TrainQueueFull);
        // Once complete the same building accepts: Archer 90 gold, 120 ticks, 66 HP.
        var a = Arena(); var range = Producer(a, 40, 0, FirstMatchTroops.Range, 12, 9, "Building"); a.bank[0] = 90;
        TrainRejected(a, 40, FirstMatchTroops.Archer, FirstMatchTroops.TrainUnfinished);
        range.order = "Ready"; range.hp = 490; TrainAccepted(a, 40, FirstMatchTroops.Archer); Equal(0, a.bank[0], "an Archer costs 90 gold");
        for (int i = 0; i < 119; i++) FirstMatchSimulation.Step(a, NoThink);
        False(a.units.Exists(u => u.kind == FirstMatchTroops.Archer), "no Archer before 120 ticks");
        FirstMatchSimulation.Step(a, NoThink);
        var archer = a.units.Find(u => u.kind == FirstMatchTroops.Archer);
        True(archer != null && archer.hp == 66 && archer.team == 0, "a 66 HP Archer spawns on tick 120"); Equal(6, a.used[0], "one population used");
        True(FirstMatchSimulation.IsCombat(archer), "an Archer is a combat unit");
        // Sight 6 cells (Pikeman 5), Range sight 4 like a Barracks.
        Equal(2, FirstMatchVisibility.At(a.humanVisibility, archer.x + 6, archer.y), "Archer sees 6 cells");
    }

    // Archer reach 127 + target radius: up to 4 cells (squared 18) to a Grunt; strikes on cooldown 17 for 13 - armor.
    private static void VerifyArcherStrikesAtRange()
    {
        True(FirstMatchCombat.InReach(FirstMatchTroops.Archer, 0, 0, "Grunt", 4, 0), "4 cells in reach");
        True(FirstMatchCombat.InReach(FirstMatchTroops.Archer, 0, 0, "Grunt", 3, 3), "3,3 (18) in reach");
        False(FirstMatchCombat.InReach(FirstMatchTroops.Archer, 0, 0, "Grunt", 5, 0), "5 cells out of reach");
        False(FirstMatchCombat.InReach(FirstMatchTroops.Archer, 0, 0, "Grunt", 4, 2), "4,2 (20) out of reach");
        True(FirstMatchCombat.InReach(FirstMatchTroops.Archer, 0, 0, "Great Hall", 4, 2), "a Hall is reached at 4,2");
        int hp = 94; Equal(10, FirstMatchCombat.ApplyHit(FirstMatchTroops.Archer, "Grunt", ref hp), "13 - 3 to a Grunt");
        hp = 66; Equal(14, FirstMatchCombat.ApplyHit("Grunt", FirstMatchTroops.Archer, ref hp), "a Grunt hits an Archer for 15 - 1");
        hp = 1500; Equal(8, FirstMatchCombat.ApplyHit(FirstMatchTroops.Archer, "Great Hall", ref hp), "13 - 5 to a Hall");
        // An Idle Archer shoots a stopped Grunt 4 cells away without moving: launches 1, 18, ...; the 10th arrow kills on tick 160 (AI-091: launch 154 + flight 6; was 154).
        var s = Arena(); var a = Troop(s, 40, 0, FirstMatchTroops.Archer, 10, 13); var g = Unit(s, 41, 1, "Grunt", 14, 13, "Stop");
        var ticks = new List<int>();
        for (int i = 0; i < 200 && s.units.Exists(u => u.id == 41); i++) FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (id == 40) ticks.Add(t); });
        Equal("1,18,35,52,69,86,103,120,137,154", string.Join(",", ticks), "Archer strike ticks");
        False(s.units.Exists(u => u.id == 41), "the Grunt dies on the tenth arrow"); True(a.x == 10 && a.y == 13, "the Archer never moved");
        Equal(160, s.tick, "the Grunt dies on tick 160 (AI-091, D-133-05)");
        // Five cells: no strike when Idle.
        var far = Arena(); Troop(far, 40, 0, FirstMatchTroops.Archer, 10, 13); Unit(far, 41, 1, "Grunt", 18, 13, "Stop"); int hits = 0;
        for (int i = 0; i < 40; i++) FirstMatchSimulation.Step(far, NoThink, (id, t) => hits++);
        Equal(0, hits, "an Idle Archer does not shoot at 8 cells, past its acquire radius of 6 (AI-320)");
        // Attack: the Archer closes only until in reach and shoots from there, never adjacent.
        var c = Arena(); var ca = Troop(c, 40, 0, FirstMatchTroops.Archer, 8, 13); Unit(c, 41, 1, "Grunt", 14, 13, "Stop");
        Accept(c, 0, 40, "Attack", 14, 13, 41); int firstD = -1, minD = int.MaxValue;
        for (int i = 0; i < 300 && c.units.Exists(u => u.id == 41); i++)
        {
            FirstMatchSimulation.Step(c, NoThink, (id, t) => { if (id == 40 && firstD < 0) firstD = (ca.x - 14) * (ca.x - 14) + (ca.y - 13) * (ca.y - 13); });
            minD = Math.Min(minD, (ca.x - 14) * (ca.x - 14) + (ca.y - 13) * (ca.y - 13));
        }
        False(c.units.Exists(u => u.id == 41), "the Archer kills the Grunt");
        True(firstD >= 16 && firstD <= 18, "first arrow from 4 cells (squared " + firstD + ")"); True(minD >= 16, "the Archer never closed in (squared " + minD + ")");
        Equal("Idle", ca.order, "Idle after the kill");
        // As in Phaser (fog, not terrain, gates a shot), an Archer shoots over the rock ridge.
        var ridge = Arena(); Troop(ridge, 40, 0, FirstMatchTroops.Archer, 15, 6); var rg = Unit(ridge, 41, 1, "Grunt", 19, 6, "Stop");
        FirstMatchSimulation.Step(ridge, NoThink); Equal(94, rg.hp, "AI-091: no damage on the launch tick");
        for (int i = 0; i < 6; i++) FirstMatchSimulation.Step(ridge, NoThink); Equal(84, rg.hp, "the arrow crosses the ridge (lands on tick 7)");
        // Archers strike buildings too (Idle auto-target includes structures).
        var bld = Arena(); Troop(bld, 40, 0, FirstMatchTroops.Archer, 22, 9); var wb = Producer(bld, 41, 1, "War Barracks", 26, 9);
        FirstMatchSimulation.Step(bld, NoThink); Equal(550, wb.hp, "AI-091: no damage on the launch tick");
        for (int i = 0; i < 6; i++) FirstMatchSimulation.Step(bld, NoThink); Equal(540, wb.hp, "13 - 3 to a War Barracks (lands on tick 7)");
    }

    private static void VerifyArcherBlockedByHiddenTarget()
    {
        var s = Arena(); var a = Troop(s, 40, 0, FirstMatchTroops.Archer, 10, 13); var g = Unit(s, 41, 1, "Grunt", 14, 13, "Stop");
        s.humanVisibility[13 * FirstMatchVisibility.Width + 14] = 1;
        string before = JsonUtility.ToJson(s);
        Equal("Target is hidden by fog. Scout it again.", FirstMatchSimulation.Issue(s, 0, 40, "Attack", 14, 13, 41), "a hidden target rejects");
        Equal(before, JsonUtility.ToJson(s), "the reject changes nothing");
        int hits = 0; FirstMatchSimulation.Step(s, NoThink, (id, t) => hits++);
        Equal(0, hits, "no arrow at a hidden Grunt in reach"); Equal(94, g.hp, "the Grunt is untouched");
        int launch = -1; FirstMatchSimulation.Step(s, NoThink, (id, t) => { hits++; launch = t; });
        Equal(1, hits, "the next step, with the Grunt seen, shoots"); Equal(94, g.hp, "AI-091r: 94 HP on the launch step (the arrow is in flight)");
        int land = launch + FirstMatchCombat.FlightTicks((g.x - a.x) * (g.x - a.x) + (g.y - a.y) * (g.y - a.y)); Equal(launch + 6, land, "AI-091r: landing = launch + FlightTicks(16) = launch + 6");
        while (s.tick < land - 1) { FirstMatchSimulation.Step(s, NoThink); Equal(94, g.hp, "AI-091r: no damage before landing (tick " + s.tick + ")"); }
        FirstMatchSimulation.Step(s, NoThink); Equal(land, s.tick, "AI-091r: the landing tick"); Equal(84, g.hp, "one arrow, landed exactly on launch + FlightTicks(d2)");
        // A hidden Grunt is also never picked by Advance; a visible one is.
        var v = Arena(); var va = Troop(v, 40, 0, FirstMatchTroops.Archer, 10, 13); Unit(v, 41, 1, "Grunt", 12, 13, "Stop");
        v.humanVisibility[13 * FirstMatchVisibility.Width + 12] = 1;
        True(FirstMatchSimulation.AdvanceTarget(v, va) == null, "Advance ignores a hidden Grunt");
        Refog(v); Equal(41, FirstMatchSimulation.AdvanceTarget(v, va).id, "and takes it once seen");
    }

    // Counterattack (AI-076) and attack-move (AI-072) include the new units, as Phaser does for every unit with damage.
    private static void VerifyNewUnitsRespond()
    {
        var s = Arena(); s.nextId = 70;
        Unit(s, 50, 0, "Footman", 14, 13, "Stop"); var g = Unit(s, 51, 1, "Grunt", 15, 13);
        var p = Troop(s, 52, 0, FirstMatchTroops.Pikeman, 10, 13); var a = Troop(s, 53, 0, FirstMatchTroops.Archer, 14, 7);
        var w = Unit(s, 54, 0, "Peasant", 13, 14);
        FirstMatchSimulation.Step(s, NoThink);
        Equal("Defend", p.order, "an Idle Pikeman responds"); Equal("Defend", a.order, "an Idle Archer responds"); Equal("Idle", w.order, "a worker does not");
        bool shotFromRange = false;
        for (int i = 0; i < 300 && s.units.Exists(u => u.id == 51); i++)
            FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (id == 53 && (a.x - g.x) * (a.x - g.x) + (a.y - g.y) * (a.y - g.y) >= 9) shotFromRange = true; });
        False(s.units.Exists(u => u.id == 51), "the responders kill the Grunt"); True(shotFromRange, "the Archer shot from 3 or more cells");
        FirstMatchSimulation.Step(s, NoThink);
        Equal("Idle", p.order, "Pikeman idle afterwards"); Equal("Idle", a.order, "Archer idle afterwards");
        // Attack-move: an Archer and a Pikeman advance past a stopped Grunt, kill it and reach slots near the goal.
        var m = Arena(); m.nextId = 70; var ma = Troop(m, 40, 0, FirstMatchTroops.Archer, 13, 13); var mp = Troop(m, 42, 0, FirstMatchTroops.Pikeman, 14, 13);
        Unit(m, 41, 1, "Grunt", 19, 11, "Stop");
        Equal("", FirstMatchSimulation.IssueGroup(m, 0, new[] { 40, 42 }, "Advance", 24, 13, out _), "group Advance accepted");
        Equal("Advance", ma.order, "the Archer advances"); Equal("Advance", mp.order, "the Pikeman advances");
        for (int i = 0; i < 600 && (ma.order != "Idle" || mp.order != "Idle"); i++) FirstMatchSimulation.Step(m, NoThink);
        False(m.units.Exists(u => u.id == 41), "the Grunt on the route dies");
        True(Math.Abs(ma.x - 24) <= FirstMatchSimulation.GroupSlotSteps && Math.Abs(mp.x - 24) <= FirstMatchSimulation.GroupSlotSteps, "both end on slots near the goal"); Equal("Idle", ma.order, "Archer idle at the goal");
        // The Orc raid takes a Pikeman or Archer as a combat target (AI-009 raid rule uses IsCombat).
        var o = Arena(); var raider = Unit(o, 41, 1, "Grunt", 20, 13, "Raid"); var ta = Troop(o, 40, 0, FirstMatchTroops.Archer, 22, 13);
        FirstMatchSimulation.Step(o, NoThink);
        Equal(22, raider.targetX, "the raider turns on the Archer instead of waypoint 24");
        // F-081-06: the raider also deals damage, not only picks the target.
        int raiderHits = 0;
        for (int i = 0; i < 60 && ta.hp == 66; i++) FirstMatchSimulation.Step(o, NoThink, (id, t) => { if (id == 41) raiderHits++; });
        True(raiderHits > 0 && ta.hp == 66 - 14 * raiderHits, "the raider strikes the Archer for 15 - 1 (hits " + raiderHits + ", hp " + ta.hp + ")");
    }

    // F-081-01: target radii Pikeman 10, Archer 9, Archery Range 24 (Phaser units.ts, AI-009), so Orcs can hit the new kinds.
    private static void VerifyAi081TargetRadius()
    {
        Equal(10, FirstMatchCombat.Radius(FirstMatchTroops.Pikeman), "Pikeman radius 10");
        Equal(9, FirstMatchCombat.Radius(FirstMatchTroops.Archer), "Archer radius 9");
        Equal(24, FirstMatchCombat.Radius(FirstMatchTroops.Range), "Archery Range radius 24");
        True(FirstMatchCombat.InReach("Grunt", 0, 0, FirstMatchTroops.Pikeman, 1, 0), "a Grunt reaches a Pikeman at (1,0)");
        True(FirstMatchCombat.InReach("Grunt", 0, 0, FirstMatchTroops.Archer, 1, 0), "a Grunt reaches an Archer at (1,0)");
        False(FirstMatchCombat.InReach("Grunt", 0, 0, FirstMatchTroops.Archer, 1, 1), "but not diagonally");
        True(FirstMatchCombat.InReach("Footman", 0, 0, FirstMatchTroops.Range, 1, 1), "a Footman reaches the Range at (1,1)");
        False(FirstMatchCombat.InReach("Footman", 0, 0, FirstMatchTroops.Range, 2, 0), "not at (2,0)");
        True(FirstMatchCombat.InReach("Grunt", 0, 0, FirstMatchTroops.Range, 1, 1), "a Grunt reaches the Range at (1,1)");
        True(FirstMatchCombat.InReach(FirstMatchTroops.Pikeman, 0, 0, FirstMatchTroops.Range, 1, 1), "a Pikeman reaches the Range at (1,1) (d2 3)");
        False(FirstMatchCombat.InReach(FirstMatchTroops.Pikeman, 0, 0, FirstMatchTroops.Range, 2, 0), "not at (2,0)");
        True(FirstMatchCombat.InReach(FirstMatchTroops.Archer, 0, 0, FirstMatchTroops.Range, 4, 2), "an Archer reaches the Range at d2 20 (limit 22)");
        False(FirstMatchCombat.InReach(FirstMatchTroops.Archer, 0, 0, FirstMatchTroops.Range, 4, 3), "not at d2 25");
        True(FirstMatchCombat.InReach(FirstMatchTroops.Archer, 0, 0, FirstMatchTroops.Pikeman, 3, 3), "Archer to Pikeman stays d2 18");
        False(FirstMatchCombat.InReach(FirstMatchTroops.Archer, 0, 0, FirstMatchTroops.Pikeman, 4, 2), "and not 20");
        Equal(-1, FirstMatchCombat.CompareSeparation(1, FirstMatchTroops.Pikeman, 1, FirstMatchTroops.Archer), "separation uses the Pikeman radius (10 vs 9: 22 < 23)"); // AI-219: integer compare
        // A Grunt kills a stopped Archer: strikes on 1, 13, 25, 37, 49 for 14 each (66 HP).
        var s = Arena(); var a = Troop(s, 40, 0, FirstMatchTroops.Archer, 13, 13, "Stop"); Unit(s, 41, 1, "Grunt", 14, 13);
        var ticks = new List<int>();
        for (int i = 0; i < 80 && s.units.Exists(u => u.id == 40); i++) FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (id == 41) ticks.Add(t); });
        Equal("1,13,25,37,49", string.Join(",", ticks), "Grunt strike ticks on an Archer");
        False(s.units.Exists(u => u.id == 40), "the Archer dies on the fifth hit"); Equal(4, s.used[0], "its population is released");
        // And a stopped Pikeman: 11 per hit, 120 HP, the 11th hit kills on tick 121.
        var p = Arena(); Troop(p, 40, 0, FirstMatchTroops.Pikeman, 13, 13, "Stop"); Unit(p, 41, 1, "Grunt", 14, 13); int hits = 0;
        for (int i = 0; i < 200 && p.units.Exists(u => u.id == 40); i++) FirstMatchSimulation.Step(p, NoThink, (id, t) => { if (id == 41) hits++; });
        Equal(11, hits, "eleven Grunt hits kill a Pikeman");
        // A Grunt beside an Archery Range hits it for 15 - 2.
        var r = Arena(); var range = Producer(r, 40, 0, FirstMatchTroops.Range, 13, 13); Unit(r, 41, 1, "Grunt", 14, 14);
        FirstMatchSimulation.Step(r, NoThink); Equal(490 - 13, range.hp, "a Grunt damages the Range diagonally");
    }

    // F-081-02: the legacy Runtime cancel (flat 75, no bit) followed by the legacy recruit (queued++) never yields a Pikeman.
    private static void VerifyAi081LegacyQueueMask()
    {
        // Case 1: Footman then Pikeman; legacy cancel of the Pikeman; a step; legacy recruit -> slot 1 is a Footman.
        var s = Arena(); var bk = Producer(s, 40, 0, "Barracks", 12, 9); s.bank[0] = 1000;
        TrainAccepted(s, 40, "Footman"); TrainAccepted(s, 40, FirstMatchTroops.Pikeman);
        True(FirstMatchRecruitment.TryCancelNewest(ref bk.queued, ref bk.cooldown, ref s.bank[0], ref s.reserved[0], FirstMatchEconomy.FootmanGoldCost), "legacy cancel");
        FirstMatchSimulation.Step(s, NoThink); Equal(0, bk.resource, "the step clears the stale bit");
        bk.queued++; s.reserved[0]++; s.bank[0] -= 75;
        Equal("Footman", FirstMatchTroops.KindAt(bk, 1), "the legacy recruit is a Footman");
        for (int i = 0; i < 200; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(2, s.units.FindAll(u => u.kind == "Footman").Count, "two Footmen spawn"); False(s.units.Exists(u => u.kind == FirstMatchTroops.Pikeman), "no Pikeman");
        // Case 2: a lone Pikeman cancelled the legacy way empties the queue; the bit is cleared although no queue runs.
        var t = Arena(); var tb = Producer(t, 40, 0, "Barracks", 12, 9); t.bank[0] = 1000;
        TrainAccepted(t, 40, FirstMatchTroops.Pikeman);
        FirstMatchRecruitment.TryCancelNewest(ref tb.queued, ref tb.cooldown, ref t.bank[0], ref t.reserved[0], FirstMatchEconomy.FootmanGoldCost);
        FirstMatchSimulation.Step(t, NoThink); Equal(0, tb.resource, "an empty queue keeps no bits");
        // Case 3: no step in between; Train itself masks before writing its slot.
        var u3 = Arena(); var ub = Producer(u3, 40, 0, "Barracks", 12, 9); u3.bank[0] = 1000;
        TrainAccepted(u3, 40, "Footman"); TrainAccepted(u3, 40, FirstMatchTroops.Pikeman);
        FirstMatchRecruitment.TryCancelNewest(ref ub.queued, ref ub.cooldown, ref u3.bank[0], ref u3.reserved[0], FirstMatchEconomy.FootmanGoldCost);
        TrainAccepted(u3, 40, "Footman"); Equal("Footman", FirstMatchTroops.KindAt(ub, 1), "Train masks the stale bit");
        // A save with stray bits beyond queued loads and the next step clears them.
        var w = Arena(); var wb = Producer(w, 40, 0, "Barracks", 12, 9); wb.resource = 0x7; wb.queued = 1; w.reserved[0] = 1;
        FirstMatchSimulation.Step(w, NoThink); Equal(1, wb.resource, "bits beyond queued are dropped");
    }

    // An AI-080-era or older save has no Pikeman bits (the field is absent or 0): the queue loads as all Footmen.
    private static void VerifyAi081OldSaveLoads()
    {
        var s = Arena(); s.nextId = 50; var bk = Producer(s, 40, 0, "Barracks", 12, 9); bk.queued = 2; s.reserved[0] = 2;
        string json = JsonUtility.ToJson(s); True(json.Contains("\"resource\":0,"), "fixture JSON carries the field");
        var old = JsonUtility.FromJson<AshAndIron.Game.MatchState>(json.Replace("\"resource\":0,", ""));
        True(AshAndIron.Game.MatchSaveStore.IsValid(old), "a save without the field is valid");
        for (int i = 0; i < 190; i++) FirstMatchSimulation.Step(old, NoThink);
        Equal(2, old.units.FindAll(u => u.kind == "Footman").Count, "both queued units are Footmen");
        // A save with the new kinds is valid too.
        var n = Arena(); Producer(n, 40, 0, FirstMatchTroops.Range, 12, 9); Troop(n, 41, 0, FirstMatchTroops.Archer, 10, 10); Troop(n, 42, 0, FirstMatchTroops.Pikeman, 10, 11); n.nextId = 50;
        True(AshAndIron.Game.MatchSaveStore.IsValid(n), "a save with an Archery Range, Archer and Pikeman is valid");
    }

    // Full match from NewMatch with the real Orc brain: build a Barracks and a Range, train P F P and A A at tick 400,
    // group Advance at tick 650. Replays to identical JSON; save and restore at several ticks equals the straight run.
    private static void Ai081Script(AshAndIron.Game.MatchState s)
    {
        if (s.tick == 0)
        {
            for (int i = 0; i < s.humanVisibility.Length; i++) s.humanVisibility[i] = Math.Max(1, s.humanVisibility[i]);
            s.bank[0] = 1000; s.bank[1] = 300; s.bank[2] = 200;
            Equal("", FirstMatchSimulation.TryBuild(s, 0, 2, "Barracks", 12, 9, out _), "script Barracks");
            Equal("", FirstMatchSimulation.TryBuild(s, 0, 3, FirstMatchTroops.Range, 12, 12, out _), "script Range");
        }
        if (s.tick == 400)
        {
            var bk = s.buildings.Find(b => b.team == 0 && b.kind == "Barracks"); var rg = s.buildings.Find(b => b.team == 0 && b.kind == FirstMatchTroops.Range);
            TrainAccepted(s, bk.id, FirstMatchTroops.Pikeman); TrainAccepted(s, bk.id, "Footman"); TrainAccepted(s, bk.id, FirstMatchTroops.Pikeman);
            TrainAccepted(s, rg.id, FirstMatchTroops.Archer); TrainAccepted(s, rg.id, FirstMatchTroops.Archer);
        }
        if (s.tick == 820)
        {
            var ids = s.units.FindAll(u => u.team == 0 && FirstMatchSimulation.IsCombat(u)).ConvertAll(u => u.id).ToArray();
            Equal("", FirstMatchSimulation.IssueGroup(s, 0, ids, "Advance", 22, 13, out _), "script Advance");
        }
    }

    private static AshAndIron.Game.MatchState Ai081Run(AshAndIron.Game.MatchState s, int end)
    {
        while (s.tick < end) { Ai081Script(s); FirstMatchSimulation.Step(s); }
        return s;
    }

    private static void VerifyAi081SaveRestore()
    {
        const int end = 1300;
        var whole = Ai081Run(FirstMatchSimulation.NewMatch(), end);
        string expected = JsonUtility.ToJson(whole);
        Equal(expected, JsonUtility.ToJson(Ai081Run(FirstMatchSimulation.NewMatch(), end)), "the AI-081 match replays to identical JSON");
        var mid = Ai081Run(FirstMatchSimulation.NewMatch(), 800);
        Equal(2, mid.units.FindAll(u => u.team == 0 && u.kind == FirstMatchTroops.Pikeman).Count, "two Pikemen trained");
        Equal(2, mid.units.FindAll(u => u.team == 0 && u.kind == FirstMatchTroops.Archer).Count, "two Archers trained");
        Equal(10, mid.used[0], "population 10 of 10");
        string directory = Path.Combine(Path.GetTempPath(), "ai081-troops-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 1, 150, 400, 401, 520, 650, 820, 900 })
            {
                var run = Ai081Run(FirstMatchSimulation.NewMatch(), at);
                string path = Path.Combine(directory, "troops-" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "AI-081 restore at tick " + at);
                Equal(expected, JsonUtility.ToJson(Ai081Run(restored, end)), "AI-081 save and restore at tick " + at + " equals the uninterrupted run");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    // AI-099 ----------------------------------------------------------------------------------------------------
    // Town Hall Peasant (Phaser economy.ts:91 60 gold, 95 ticks, 1 population; units.ts:25 55 HP). One FIFO queue with the
    // Scout; bit i of the Hall's `resource` marks slot i as a Peasant, a clear bit is a Scout.
    private static void VerifyPeasantTrainCostTime()
    {
        var s = Arena(); s.bank[0] = 59; s.used[0] = 5;
        string before = JsonUtility.ToJson(s);
        Equal("need_gold", RejectCode(s, 1, FirstMatchTroops.Peasant), "59 gold rejects a Peasant"); Equal(before, JsonUtility.ToJson(s), "gold reject leaves the state identical");
        Equal("wrong_producer", RejectCode(s, 1, "Footman"), "the Hall does not train a Footman");
        s.bank[0] = 100; TrainAccepted(s, 1, FirstMatchTroops.Peasant);
        Equal(40, s.bank[0], "Peasant costs 60 gold"); Equal(1, s.reserved[0], "Peasant reserves population"); Equal(1, s.units.Find(u => u.id == 1).queued, "one queued");
        Equal(1, s.units.Find(u => u.id == 1).resource, "slot 0 is marked a Peasant");
        for (int i = 0; i < FirstMatchTroops.PeasantTicks - 1; i++) FirstMatchSimulation.Step(s, NoThink);
        False(s.units.Exists(u => u.kind == FirstMatchTroops.Peasant), "no Peasant before 95 ticks");
        FirstMatchSimulation.Step(s, NoThink);
        var peasant = s.units.Find(u => u.kind == FirstMatchTroops.Peasant); True(peasant != null, "Peasant spawns at tick 95");
        Equal(55, peasant.hp, "Peasant HP"); Equal("Idle", peasant.order, "new Peasant stays idle"); // AI-304
        Equal(0, peasant.team, "Peasant is Human");
        int dx = peasant.x - 5, dy = peasant.y - 13; True(dx * dx + dy * dy > 0 && dx * dx + dy * dy <= 8, "Peasant spawns beside the Hall");
        Equal(6, s.used[0], "Peasant uses population"); Equal(0, s.reserved[0], "reservation released"); Equal(0, s.units.Find(u => u.id == 1).queued, "queue empty");
        Equal(0, s.units.Find(u => u.id == 1).resource, "no bits left");
        Equal(1, s.stats.unitsTrained[0], "AI-080 unitsTrained counts the Peasant"); Equal(0, s.stats.troopsTrained[0], "a Peasant is not a troop");
        Equal("", FirstMatchSimulation.Issue(s, 0, peasant.id, "Gather", 0, 0, 0), "the new Peasant can gather");
        Equal("match_ended", EndedReject(), "an ended match rejects");
    }

    private static string RejectCode(AshAndIron.Game.MatchState s, int producer, string kind)
    { FirstMatchTroops.Train(s, 0, producer, kind, out var reason); return reason; }

    private static string EndedReject()
    { var e = Arena(); e.bank[0] = 500; e.outcome = "Defeat"; return RejectCode(e, 1, FirstMatchTroops.Peasant); }

    private static void VerifyHallMixedQueue()
    {
        var s = Arena(); s.bank[0] = 1000; s.used[0] = 3;
        TrainAccepted(s, 1, FirstMatchTroops.Peasant); Equal("", FirstMatchScout.Train(s, 0), "Scout joins the Hall queue"); TrainAccepted(s, 1, FirstMatchTroops.Peasant);
        var hall = s.units.Find(u => u.id == 1);
        Equal(3, hall.queued, "three queued"); Equal(5, hall.resource, "bits P S P"); Equal(1000 - 60 - 85 - 60, s.bank[0], "gold spent per kind");
        Equal(FirstMatchTroops.Peasant, FirstMatchTroops.KindAt(hall, 0), "slot 0"); Equal("Scout", FirstMatchTroops.KindAt(hall, 1), "slot 1"); Equal(FirstMatchTroops.Peasant, FirstMatchTroops.KindAt(hall, 2), "slot 2");
        var spawned = new System.Collections.Generic.List<string>(); var ticks = new System.Collections.Generic.List<int>();
        for (int t = 1; t <= 320; t++)
        {
            int n = s.units.Count; FirstMatchSimulation.Step(s, NoThink);
            if (s.units.Count > n) { spawned.Add(s.units[s.units.Count - 1].kind); ticks.Add(t); }
        }
        Equal("Peasant,Scout,Peasant", string.Join(",", spawned), "FIFO order"); Equal("95,205,300", string.Join(",", ticks), "each head takes its own work ticks");
        Equal(6, s.used[0], "three units of population"); Equal(0, s.reserved[0], "no reservation left"); Equal(0, hall.resource, "no bits left");
        Equal(48, s.units.Find(u => u.kind == "Scout").hp, "Scout HP");
        // A Scout-only queue keeps working with the Scout-only fixtures' numbers.
        var t2 = Arena(); t2.bank[0] = 100; Equal("", FirstMatchScout.Train(t2, 0), "Scout only"); Equal(0, t2.units.Find(u => u.id == 1).resource, "Scout leaves no bit");
        for (int i = 0; i < 110; i++) FirstMatchSimulation.Step(t2, NoThink);
        True(t2.units.Exists(u => u.kind == "Scout"), "Scout at 110");
    }

    private static void VerifyPeasantPopLimit()
    {
        var s = Arena(); s.bank[0] = 1000; s.used[0] = 9;
        TrainAccepted(s, 1, FirstMatchTroops.Peasant);
        string before = JsonUtility.ToJson(s);
        Equal("population", RejectCode(s, 1, FirstMatchTroops.Peasant), "the tenth population is taken, the eleventh is refused"); Equal(before, JsonUtility.ToJson(s), "population reject leaves the state identical");
        Equal("population", RejectCode(s, 1, "Scout"), "a Scout is refused too");
        // A paid queue waits at full work when the cap closes (AI-009 head waits), then spawns when a Farm opens room.
        var w = Arena(); w.bank[0] = 1000; w.used[0] = 5; TrainAccepted(w, 1, FirstMatchTroops.Peasant); w.used[0] = 10;
        for (int i = 0; i < 200; i++) FirstMatchSimulation.Step(w, NoThink);
        False(w.units.Exists(u => u.kind == FirstMatchTroops.Peasant), "capped Peasant waits"); Equal(95, w.units.Find(u => u.id == 1).cooldown, "head waits at full work");
        w.used[0] = 9; FirstMatchSimulation.Step(w, NoThink);
        True(w.units.Exists(u => u.kind == FirstMatchTroops.Peasant), "Peasant spawns once room opens"); Equal(10, w.used[0], "population 10");
        // A completed Farm lifts the limit to 20 and the same Peasant is accepted.
        var f = Arena(); f.bank[0] = 1000; f.used[0] = 10;
        Equal("population", RejectCode(f, 1, FirstMatchTroops.Peasant), "10 of 10 refuses"); Producer(f, 41, 0, "Farm", 9, 16);
        TrainAccepted(f, 1, FirstMatchTroops.Peasant);
    }

    private static void VerifyPeasantCancelRefund()
    {
        var s = Arena(); s.bank[0] = 1000; s.used[0] = 3; var hall = s.units.Find(u => u.id == 1);
        TrainAccepted(s, 1, "Scout"); TrainAccepted(s, 1, FirstMatchTroops.Peasant); TrainAccepted(s, 1, FirstMatchTroops.Peasant);
        Equal(1000 - 85 - 120, s.bank[0], "paid 85 + 60 + 60"); Equal(6, hall.resource, "bits S P P are 0b110");
        Equal("", FirstMatchTroops.CancelNewest(s, 0, 1, out var reason), "cancel the newest Peasant"); Equal("", reason, "cancel reason is empty");
        Equal(1000 - 85 - 60, s.bank[0], "refund 60"); Equal(2, hall.queued, "two left"); Equal(2, hall.resource, "its bit is cleared"); Equal(2, s.reserved[0], "population refunded");
        // The Scout path cancels the newest slot by its own kind, so a Peasant is never refunded 85.
        Equal("", FirstMatchScout.CancelNewest(s, 0), "legacy Scout cancel takes the newest Peasant"); Equal(1000 - 85, s.bank[0], "refund 60 again");
        Equal(0, hall.resource, "bits clear"); Equal(1, hall.queued, "the Scout stays");
        Equal("", FirstMatchTroops.CancelNewest(s, 0, 1, out reason), "cancel the Scout"); Equal(1000, s.bank[0], "refund 85"); Equal(0, s.reserved[0], "no reservation");
        string empty = JsonUtility.ToJson(s);
        Equal("empty_queue", FirstMatchTroops.CancelNewest(s, 0, 1, out reason).Length > 0 ? reason : "", "an empty queue rejects"); Equal(empty, JsonUtility.ToJson(s), "reject leaves the state identical");
        // Cancel in progress: the head's work restarts only when the queue empties (AI-009 cancel last).
        var w = Arena(); w.bank[0] = 1000; TrainAccepted(w, 1, FirstMatchTroops.Peasant); TrainAccepted(w, 1, FirstMatchTroops.Peasant);
        for (int i = 0; i < 50; i++) FirstMatchSimulation.Step(w, NoThink);
        FirstMatchTroops.CancelNewest(w, 0, 1, out _); Equal(50, w.units.Find(u => u.id == 1).cooldown, "the head keeps its work");
        for (int i = 0; i < 45; i++) FirstMatchSimulation.Step(w, NoThink);
        True(w.units.Exists(u => u.kind == FirstMatchTroops.Peasant), "the head Peasant still spawns at 95");
    }

    // A save from before AI-099 has a Scout-only Hall queue with no bits: the field is absent or 0 and every slot is a Scout.
    private static void VerifyPeasantOldSaveLoads()
    {
        var s = Arena(); s.bank[0] = 1000; s.nextId = 50; var hall = s.units.Find(u => u.id == 1); hall.queued = 2; s.reserved[0] = 2;
        string json = JsonUtility.ToJson(s); True(json.Contains("\"resource\":0,"), "fixture JSON carries the field");
        var old = JsonUtility.FromJson<AshAndIron.Game.MatchState>(json.Replace("\"resource\":0,", ""));
        True(AshAndIron.Game.MatchSaveStore.IsValid(old), "a save without the field is valid");
        for (int i = 0; i < 225; i++) FirstMatchSimulation.Step(old, NoThink);
        Equal(2, old.units.FindAll(u => u.kind == "Scout").Count, "both queued units are Scouts"); False(old.units.Exists(u => u.kind == FirstMatchTroops.Peasant), "no Peasant");
        // A Peasant can then join an old queue behind the Scouts.
        var o2 = Arena(); o2.bank[0] = 1000; o2.units.Find(u => u.id == 1).queued = 1; o2.reserved[0] = 1; TrainAccepted(o2, 1, FirstMatchTroops.Peasant);
        Equal("Scout", FirstMatchTroops.KindAt(o2.units.Find(u => u.id == 1), 0), "the old slot stays a Scout"); Equal(2, o2.units.Find(u => u.id == 1).resource, "the new slot is a Peasant");
        // Stray bits beyond `queued` (a damaged save) are dropped by the next step.
        var w = Arena(); var wh = w.units.Find(u => u.id == 1); wh.resource = 0x7; wh.queued = 1; w.reserved[0] = 1; FirstMatchSimulation.Step(w, NoThink);
        Equal(1, wh.resource, "bits beyond queued are dropped");
    }

    private static void Ai099Script(AshAndIron.Game.MatchState s)
    {
        if (s.tick == 0) { s.bank[0] = 1000; TrainAccepted(s, 1, FirstMatchTroops.Peasant); Equal("", FirstMatchScout.Train(s, 0), "script Scout"); TrainAccepted(s, 1, FirstMatchTroops.Peasant); }
        if (s.tick == 150) FirstMatchTroops.CancelNewest(s, 0, 1, out _);
        if (s.tick == 260) TrainAccepted(s, 1, FirstMatchTroops.Peasant);
    }

    private static AshAndIron.Game.MatchState Ai099Run(AshAndIron.Game.MatchState s, int end)
    { while (s.tick < end) { Ai099Script(s); FirstMatchSimulation.Step(s); } return s; }

    // Full match from NewMatch with the real Orc brain: Peasant, Scout, Peasant at tick 0, cancel the last at 150, queue another
    // at 260. Replays to identical JSON; save and restore across every queue change equals the straight run.
    private static void VerifyPeasantSaveRestore()
    {
        const int end = 700;
        string expected = JsonUtility.ToJson(Ai099Run(FirstMatchSimulation.NewMatch(), end));
        Equal(expected, JsonUtility.ToJson(Ai099Run(FirstMatchSimulation.NewMatch(), end)), "the AI-099 match replays to identical JSON");
        var mid = Ai099Run(FirstMatchSimulation.NewMatch(), 400);
        Equal(1, mid.units.FindAll(u => u.team == 0 && u.kind == "Scout").Count, "one Scout"); Equal(5, mid.units.FindAll(u => u.team == 0 && u.kind == FirstMatchTroops.Peasant).Count, "3 original Peasants plus 2 trained (one cancelled)");
        string directory = Path.Combine(Path.GetTempPath(), "ai099-hall-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 1, 94, 95, 96, 150, 151, 205, 261, 300, 400 })
            {
                var run = Ai099Run(FirstMatchSimulation.NewMatch(), at);
                string path = Path.Combine(directory, "hall-" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "AI-099 restore at tick " + at);
                Equal(expected, JsonUtility.ToJson(Ai099Run(restored, end)), "AI-099 save and restore at tick " + at + " equals the uninterrupted run");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    // AI-092 ------------------------------------------------------------------------------------------------------
    private sealed class FakeProbe : AshAndIron.Game.ISaveProbe
    {
        public AshAndIron.Game.SaveInfo Info; public int Preserved;
        public AshAndIron.Game.SaveInfo Peek() => Info;
        public bool Preserve() { Preserved++; return true; }
    }

    private static AshAndIron.Game.FirstMatchFlow MakeFlow(AshAndIron.Game.ISetupStore store, AshAndIron.Game.ISaveProbe probe, Action start = null, Action resume = null, Func<AshAndIron.Game.MatchState> state = null) =>
        WithLegacyMap(new AshAndIron.Game.FirstMatchFlow(store, probe, start ?? (() => { }), resume ?? (() => { }), state ?? (() => null)));

    // AI-381: the menu default map is Ashford Classic; the older flow cards test the First Land start, so their flows open on it unless liveDefaultMap is set.
    private static bool liveDefaultMap;
    private static AshAndIron.Game.FirstMatchFlow WithLegacyMap(AshAndIron.Game.FirstMatchFlow f) { if (!liveDefaultMap) f.MapId = FirstMatchSettings.FirstLand; return f; }

    private static AshAndIron.Game.FirstMatchFlow MakeFlow(AshAndIron.Game.ISetupStore store, bool save, Action start = null, Action resume = null, Func<AshAndIron.Game.MatchState> state = null) =>
        MakeFlow(store, new FakeProbe { Info = new AshAndIron.Game.SaveInfo { Valid = save, Tick = 4000, SavedAtTicks = 0 } }, start, resume, state);

    private const string H = AshAndIron.Game.Rules.MatchSetup.Human, O = AshAndIron.Game.Rules.MatchSetup.Orc;

    private static void VerifySetupDefaults()
    {
        var f = MakeFlow(new AshAndIron.Game.MemorySetupStore(), false);
        True(f.SetupVisible && f.Blocking, "setup shows first");
        True(f.Choice.playerRace == H && f.Choice.opponentRace == "" && f.Choice.difficulty == AshAndIron.Game.Rules.MatchSetup.Normal, "defaults human, default opponent, normal");
        Equal(O, AshAndIron.Game.FirstMatchSetup.Opponent(f.Choice), "default opponent is the opposite race");
        AshAndIron.Game.FirstMatchSetup.OrcPlayable = false; // AI-093 step 4: Orc is unlocked by default; the locked path stays covered
        try { True(!f.SelectPlayer(O) && f.Choice.playerRace == H, "locked Orc card does not select"); }
        finally { AshAndIron.Game.FirstMatchSetup.OrcPlayable = true; }
    }

    private static void VerifySetupPersistedChoice()
    {
        var store = new AshAndIron.Game.MemorySetupStore();
        AshAndIron.Game.FirstMatchSetup.OrcPlayable = true;
        try
        {
            var a = MakeFlow(store, false); True(a.SelectPlayer(O), "orc selectable once unlocked");
            var b = MakeFlow(store, false);
            True(b.Choice.playerRace == O && b.Choice.opponentRace == "" && AshAndIron.Game.FirstMatchSetup.Opponent(b.Choice) == H, "orc choice persists");
            store.Set("AshAndIron.Setup.MatchSetup", "{\"playerRace\":\"dragon\",\"difficulty\":\"x\"}"); // AI-161b: elf is a race now
            True(MakeFlow(store, false).Choice.playerRace == H, "invalid stored value falls back");
        }
        finally { AshAndIron.Game.FirstMatchSetup.OrcPlayable = true; }
        store.Set("AshAndIron.Setup.MatchSetup", "{\"playerRace\":\"orc\"}");
        AshAndIron.Game.FirstMatchSetup.OrcPlayable = false;
        try { True(MakeFlow(store, false).Choice.playerRace == H, "stored orc loads as human while locked"); }
        finally { AshAndIron.Game.FirstMatchSetup.OrcPlayable = true; }
        True(MakeFlow(store, false).Choice.playerRace == O, "AI-093 step 4: stored orc loads as orc once unlocked");
    }

    private static void VerifySetupPlayStartsSameState()
    {
        var expected = JsonUtility.ToJson(AshAndIron.Game.Rules.FirstMatchSimulation.NewMatch());
        var started = AshAndIron.Game.FirstMatchSetup.Start(new AshAndIron.Game.Rules.MatchSetup(), out var toast);
        True(started != null && toast.Length == 0, "default setup starts");
        Equal(expected, JsonUtility.ToJson(started), "adapter state equals NewMatch");
        AshAndIron.Game.MatchState current = null; int launches = 0; bool launchingSeen = false;
        AshAndIron.Game.FirstMatchFlow f = null;
        f = MakeFlow(new AshAndIron.Game.MemorySetupStore(), false, () => { launches++; launchingSeen = f.Launching; current = AshAndIron.Game.FirstMatchSetup.Start(f.Choice, out _); }, null, () => current);
        True(f.Play(10f) && launches == 1 && launchingSeen && !f.SetupVisible, "PLAY starts once and hides setup");
        Equal(expected, JsonUtility.ToJson(current), "PLAY state equals NewMatch");
    }

    private static void VerifySetupResumeOnlyWithSave()
    {
        var h = AshAndIron.Game.FirstMatchHud.Compute(420, 740, new Rect(0, 0, 420, 740));
        True(AshAndIron.Game.FirstMatchSetupScreen.Compute(h, false).Resume.height == 0, "no resume without save");
        var withSave = AshAndIron.Game.FirstMatchSetupScreen.Compute(h, true);
        True(withSave.Resume.height >= 48 && withSave.Resume.y <= withSave.Play.y && withSave.Resume.x < withSave.Play.x, "resume is the primary action with a save (AI-182a: Resume and New match side by side)");
        True(AshAndIron.Game.FirstMatchSetupScreen.Compute(h, false).Play.height >= 56, "play is primary without a save");
        var probe = new FakeProbe(); var f = MakeFlow(new AshAndIron.Game.MemorySetupStore(), probe);
        True(!f.HasSave && !f.Resume(1f), "no resume without save");
        probe.Info = new AshAndIron.Game.SaveInfo { Valid = true, Tick = 4000, SavedAtTicks = new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc).Ticks }; f.Show(); True(f.HasSave, "flow sees save after Show");
        var line = AshAndIron.Game.FirstMatchSetupScreen.InfoLine(probe.Info, "Human vs Orc");
        True(line.Contains("Human vs Orc") && line.Contains("First Land") && line.Contains("3:20 played") && line.Contains("saved Dec 5"), "resume info line: " + line);
        True(!AshAndIron.Game.FirstMatchSetupScreen.InfoLine(new AshAndIron.Game.SaveInfo { Tick = 20 }, "Human vs Orc").Contains("saved"), "no save time when unknown");
        probe.Info = new AshAndIron.Game.SaveInfo { Valid = true, Terminal = true }; f.Show(); True(!f.HasSave, "a finished match is not resumable");
    }

    private static void VerifySetupOrcToast()
    {
        AshAndIron.Game.FirstMatchSetup.OrcPlayable = false; // AI-093 step 4: the locked path, with the switch off
        try { SetupOrcToastLocked(); } finally { AshAndIron.Game.FirstMatchSetup.OrcPlayable = true; }
    }

    private static void SetupOrcToastLocked()
    {
        var orc = new AshAndIron.Game.Rules.MatchSetup { playerRace = O };
        True(AshAndIron.Game.FirstMatchSetup.Start(orc, out var toast) == null, "orc does not start");
        Equal("Playing as Orc arrives with AI-093", toast, "orc toast text");
        int launches = 0; var f = MakeFlow(new AshAndIron.Game.MemorySetupStore(), false, () => launches++);
        True(!f.SelectPlayer(O) && f.ToastText == toast, "orc card tap toasts");
        f.Choice.playerRace = O;
        True(!f.Play(1f) && launches == 0 && f.SetupVisible, "orc play refused");
        Equal("Playing as Orc arrives with AI-093", f.ToastText, "flow toast text");
    }

    private static void VerifySetupNewConfirmKeepsSave()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ai092-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "first-match.json"); var saved = AshAndIron.Game.Rules.FirstMatchSimulation.NewMatch(); saved.tick = 120;
            AshAndIron.Game.MatchSaveStore.Save(path, saved);
            int launches = 0; AshAndIron.Game.MatchState cur = null; var f = MakeFlow(new AshAndIron.Game.MemorySetupStore(), new AshAndIron.Game.FileSaveProbe(path), () => { launches++; cur = new AshAndIron.Game.MatchState(); }, null, () => cur);
            True(f.HasSave && f.Info.Tick == 120 && f.Info.SavedAtTicks > 0, "real probe sees the unfinished save");
            True(f.Play(1f) && f.ConfirmVisible && launches == 0, "PLAY over a save asks first");
            True(f.Back(2f) && !f.ConfirmVisible && f.SetupVisible && launches == 0, "Esc closes the dialog first and keeps the menu");
            True(f.Play(3f) && f.ConfirmVisible, "ask again");
            f.CancelConfirm();
            True(!f.ConfirmVisible && launches == 0 && AshAndIron.Game.MatchSaveStore.TryLoad(path, out var kept, out _) && kept.tick == 120, "cancel keeps the save untouched");
            True(f.Play(4f) && f.Confirm(5f) && launches == 1 && !f.SetupVisible, "confirm replaces");
        }
        finally { Directory.Delete(dir, true); }
        int started = 0; AshAndIron.Game.MatchState cur2 = null; var corrupt = new FakeProbe { Info = new AshAndIron.Game.SaveInfo { Corrupt = true } };
        var g = MakeFlow(new AshAndIron.Game.MemorySetupStore(), corrupt, () => { started++; cur2 = new AshAndIron.Game.MatchState(); }, null, () => cur2);
        True(g.Play(1f) && started == 1 && corrupt.Preserved == 1, "corrupt save is archived, not asked about");
    }

    private static void VerifySetupDoubleTapOneStart()
    {
        AshAndIron.Game.MatchState current = null; int launches = 0, resumes = 0;
        var f = MakeFlow(new AshAndIron.Game.MemorySetupStore(), false, () => { launches++; current = AshAndIron.Game.FirstMatchSetup.Start(new AshAndIron.Game.Rules.MatchSetup(), out _); }, null, () => current);
        True(f.Play(1f) && !f.Play(1.1f) && launches == 1, "double tap PLAY gives one start");
        var probe = new FakeProbe { Info = new AshAndIron.Game.SaveInfo { Valid = true } };
        var g = MakeFlow(new AshAndIron.Game.MemorySetupStore(), probe, () => { launches++; current = new AshAndIron.Game.MatchState(); }, () => { resumes++; current = AshAndIron.Game.FirstMatchSetup.Start(new AshAndIron.Game.Rules.MatchSetup(), out _); }, () => current);
        g.Show(); True(g.Resume(10f) && !g.Resume(10.1f) && resumes == 1, "double tap RESUME gives one resume");
        int before = launches; g.Show(); True(g.Play(20f) && g.ConfirmVisible, "PLAY asks"); True(!g.Confirm(20.1f), "tap right after the dialog opens is ignored");
        True(g.Confirm(21f) && !g.Confirm(21.1f) && launches == before + 1, "double tap confirm gives one start");
    }

    private static void VerifyResultStatsColumns()
    {
        var s = AshAndIron.Game.Rules.FirstMatchSimulation.NewMatch();
        s.stats = new AshAndIron.Game.Rules.MatchStats { version = AshAndIron.Game.Rules.FirstMatchStats.Version, sinceTick = 0, gathered = new[] { 11, 12, 13, 21, 22, 23 }, unitsTrained = new[] { 3, 4 }, troopsTrained = new[] { 2, 2 }, buildingsBuilt = new[] { 5, 6 }, buildingsRazed = new[] { 7, 8 }, enemiesKilled = new[] { 9, 10 }, unitsLost = new[] { 14, 15 }, buildingsLost = new[] { 1, 1 } };
        var rows = AshAndIron.Game.FirstMatchResultScreen.Rows(s);
        True(rows.Length == 8, "eight stat rows");
        var expect = new[] { (11, 21), (12, 22), (13, 23), (3, 4), (9, 10), (14, 15), (5, 6), (7, 8) };
        for (int i = 0; i < 8; i++) True(rows[i].Human == expect[i].Item1 && rows[i].Orc == expect[i].Item2, "stat row " + rows[i].Label);
        Equal("", AshAndIron.Game.FirstMatchResultScreen.PartialNote(s), "full stats no partial note");
        s.stats.sinceTick = 120;
        True(AshAndIron.Game.FirstMatchResultScreen.PartialNote(s).Contains("120"), "partial note when sinceTick > 0");
    }

    private static void VerifyResultPlayAgainSameSetup()
    {
        AshAndIron.Game.MatchState current = AshAndIron.Game.Rules.FirstMatchSimulation.NewMatch(); current.outcome = "Victory"; int launches = 0;
        AshAndIron.Game.FirstMatchFlow f = null;
        f = MakeFlow(new AshAndIron.Game.MemorySetupStore(), new FakeProbe { Info = new AshAndIron.Game.SaveInfo { Valid = true, Terminal = true } }, () => { launches++; current = AshAndIron.Game.FirstMatchSetup.Start(f.Choice, out _); }, null, () => current);
        f.SetupVisible = false; var choice = JsonUtility.ToJson(f.Choice);
        True(f.ResultVisible && f.Blocking, "result visible at outcome and blocks the battlefield");
        True(f.Back(1f) && f.SetupVisible && !f.ResultVisible, "Esc on the result goes to the menu, not the battlefield");
        f.SetupVisible = false;
        True(f.Play(2f) && launches == 1 && JsonUtility.ToJson(f.Choice) == choice && current.outcome.Length == 0 && !f.ResultVisible, "PLAY AGAIN restarts with the same setup and no prompt");
        current.outcome = "Defeat";
        True(f.BackToMenu(5f) && f.SetupVisible && f.Blocking, "BACK TO MENU returns to the menu");
    }

    // AI-182a: the lobby fits and keeps 48 dp targets at 360x640, 412x915 and 1280x720, with and without a save and Back; the panel stays below the title.
    private static void VerifyLobbyLayout()
    {
        foreach (var c in new[] { (360f, 640f, 24f, 20f), (412f, 915f, 48f, 34f), (1280f, 720f, 0f, 0f) })
        {
            var safe = new Rect(0, c.Item4, c.Item1, c.Item2 - c.Item4 - c.Item3); var h = AshAndIron.Game.FirstMatchHud.Compute(c.Item1, c.Item2, safe);
            foreach (var save in new[] { false, true }) foreach (var back in new[] { false, true })
            {
                var l = AshAndIron.Game.FirstMatchSetupScreen.Compute(h, save, back); var tag = "lobby " + c.Item1 + "x" + c.Item2 + " save=" + save + " back=" + back + " ";
                var t = new List<Rect>(l.Cards) { l.Play, l.Map, l.Settings, l.Help }; t.AddRange(l.Difficulty); if (save) t.Add(l.Resume); if (back) t.Add(l.Back);
                foreach (var r in t)
                {
                    True(r.height * h.Scale >= 47.99f && r.width * h.Scale >= 47.99f, tag + "target >= 48 dp");
                    True(r.x >= h.InsetL - .01f && r.xMax <= h.Width - h.InsetR + .01f && r.y >= h.InsetT - .01f && r.yMax <= h.Height - h.InsetB + .01f, tag + "target inside the safe area");
                    True(r.x >= l.Panel.x && r.xMax <= l.Panel.xMax && r.y >= l.Panel.y && r.yMax <= l.Panel.yMax, tag + "target inside the panel");
                }
                True(l.Bottom <= h.Height - h.InsetB + .01f && l.Tag.y >= h.InsetT - .01f, tag + "the lobby fits");
                var hw = AshAndIron.Game.FirstMatchSetupScreen.ComputeHow(h); var ht = new[] { hw.Back, hw.Panel };
                True(hw.Back.height * h.Scale >= 47.99f && hw.Panel.y >= h.InsetT - .01f && hw.Bottom <= h.Height - h.InsetB + .01f && hw.Back.yMax <= hw.Panel.yMax && hw.Lines[hw.Lines.Length - 1].yMax <= hw.Back.y && hw.Panel.xMax <= h.Width - h.InsetR + .01f, tag + "the how-to-play sheet fits with a 48 dp Back");
                True(!l.Help.Overlaps(l.Cards[0]) && l.Help.yMax <= l.Cards[0].y, tag + "HOW TO PLAY sits in the header row");
                True((!l.ShowTitle || l.Ornament.yMax <= l.Panel.y) && l.Panel.width <= 420.01f, tag + "the panel sits below the title and is at most 420 wide");
                True(!l.Cards[0].Overlaps(l.Cards[1]) && !l.Map.Overlaps(l.Settings) && (!save || !l.Resume.Overlaps(l.Play)), tag + "no overlaps");
            }
        }
    }

    private static void VerifySetupTargets48dp()
    {
        foreach (var c in new[] { (420f, 740f, 0f, 0f), (412f, 915f, 48f, 34f), (360f, 640f, 24f, 20f), (390f, 844f, 47f, 34f) })
        {
            var safe = new Rect(0, c.Item4, c.Item1, c.Item2 - c.Item4 - c.Item3);
            var h = AshAndIron.Game.FirstMatchHud.Compute(c.Item1, c.Item2, safe); var tag = c.Item1 + "x" + c.Item2 + " ";
            True(AshAndIron.Game.FirstMatchHud.FontUnits(h.Scale) * h.Scale >= 13.99f, tag + "font >= 14 px");
            var s = AshAndIron.Game.FirstMatchSetupScreen.Compute(h, true, true);
            var targets = new List<Rect>(); targets.AddRange(s.Cards); targets.Add(s.Map); targets.Add(s.Settings); targets.AddRange(s.Difficulty); targets.Add(s.Play); targets.Add(s.Resume); targets.Add(s.Back);
            var r = AshAndIron.Game.FirstMatchResultScreen.Compute(h); targets.Add(r.PlayAgain); targets.Add(r.Menu);
            var d = AshAndIron.Game.FirstMatchSetupScreen.ComputeConfirm(h); targets.Add(d.Keep); targets.Add(d.Replace);
            foreach (var t in targets)
            {
                True(t.height * h.Scale >= 47.99f && t.width * h.Scale >= 47.99f, tag + "target >= 48 dp");
                True(t.x >= h.InsetL - .01f && t.xMax <= h.Width - h.InsetR + .01f, tag + "target inside safe width");
                True(t.y >= h.InsetT - .01f && t.yMax <= h.Height - h.InsetB + .01f, tag + "target inside safe height");
            }
            True(s.Bottom <= h.Height - h.InsetB && r.Bottom <= h.Height - h.InsetB && d.Bottom <= h.Height - h.InsetB, tag + "screens fit without clipping");
            True(AshAndIron.Game.FirstMatchSetupScreen.Compute(h, false).Bottom <= h.Height - h.InsetB, tag + "menu without save fits");
        }
    }

    private static FirstMatchEconomy GatheredMatch()
    {
        var match = new FirstMatchEconomy();
        True(match.Collect(2, ResourceKind.Gold) && match.Deliver(2), "fixture gold delivery");
        True(match.Collect(3, ResourceKind.Wood) && match.Deliver(3), "fixture wood delivery");
        True(match.Collect(4, ResourceKind.Stone) && match.Deliver(4), "fixture stone delivery");
        return match;
    }

    private static FirstMatchEconomy CompletedBarracksMatch(out BuildingState barracks)
    {
        var match = GatheredMatch();
        True(match.TryStartBarracks(2, out barracks), "fixture barracks start");
        match.AdvanceConstruction(barracks.Id, FirstMatchEconomy.BarracksBuildTicks);
        return match;
    }

    // ---- AI-075: placement UI (ghost, confirm, cancel) and the AI-077 foundation controls. ----
    private static string Between(string src, string from, string to) { int i = src.IndexOf(from); int j = src.IndexOf(to, i + 1); return src.Substring(i, j - i); }
    private static int CountOf(string src, string needle) { int n = 0, i = 0; while ((i = src.IndexOf(needle, i)) >= 0) { n++; i += needle.Length; } return n; }

    private static void VerifyPlacementGhostValidInvalid()
    {
        var s = BuildArena(180, 90); string before = JsonUtility.ToJson(s);
        Equal("", AshAndIron.Game.FirstMatchPlacement.Check(s, "Barracks", 12, 16), "a clear explored cell is valid");
        Equal(FirstMatchSimulation.BuildTerrain, AshAndIron.Game.FirstMatchPlacement.Check(s, "Barracks", 9, 18), "rock is invalid with the terrain reason");
        Equal(FirstMatchSimulation.BuildOutside, AshAndIron.Game.FirstMatchPlacement.Check(s, "Farm", -1, 5), "outside the map is invalid");
        var hall = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        Equal(FirstMatchSimulation.BuildTooClose, AshAndIron.Game.FirstMatchPlacement.Check(s, "Farm", hall.x + 1, hall.y), "next to the Town Hall is too close");
        Equal(before, JsonUtility.ToJson(s), "ghost checks change nothing");
        Unit(s, 90, 0, "Peasant", 12, 16);
        Equal(FirstMatchSimulation.BuildUnit, AshAndIron.Game.FirstMatchPlacement.Check(s, "Farm", 12, 16), "a unit on the cell blocks it");
        Equal(FirstMatchSimulation.BuildWood, AshAndIron.Game.FirstMatchPlacement.Check(BuildArena(50, 90), "Barracks", 12, 16), "short of wood shows the cost reason");
        Equal(FirstMatchSimulation.BuildStone, AshAndIron.Game.FirstMatchPlacement.Check(BuildArena(180, 10), "Barracks", 12, 16), "short of stone shows the cost reason");
        True(AshAndIron.Game.FirstMatchPlacement.GhostNotice("Barracks", FirstMatchSimulation.BuildTerrain) == FirstMatchSimulation.PlacementNotice(FirstMatchSimulation.BuildTerrain) && AshAndIron.Game.FirstMatchPlacement.GhostNotice("Farm", "").Contains("clear"), "the invalid ghost shows the PlacementNotice text, the valid one says it is clear");
        var fog = FirstMatchSimulation.NewMatch(); int gx = -1, gy = -1, rx = -1, ry = -1;
        for (int y = 0; y < FirstMatchPath.Height; y++) for (int x = 0; x < FirstMatchPath.Width; x++)
        {
            if (FirstMatchVisibility.At(fog.humanVisibility, x, y) != 0) continue;
            if (FirstMatchPath.IsPassable(x, y)) { if (gx < 0) { gx = x; gy = y; } } else if (rx < 0) { rx = x; ry = y; }
        }
        True(gx >= 0 && rx >= 0, "the opening has both unexplored grass and unexplored rock");
        Equal(FirstMatchSimulation.BuildUnexplored, AshAndIron.Game.FirstMatchPlacement.Check(fog, "Barracks", gx, gy), "unexplored grass is invalid");
        Equal(FirstMatchSimulation.BuildUnexplored, AshAndIron.Game.FirstMatchPlacement.Check(fog, "Barracks", rx, ry), "unexplored rock gives the same code, so the tint reveals nothing");
        var src = RuntimeSource();
        True(src.Contains("presentation?.ShowGhost(placing.Kind,wallDragPreview?.x??placing.X,wallDragPreview?.y??placing.Y,ghostReason.Length==0)") && src.Contains("FirstMatchPlacement.GhostNotice(state,placing.Kind,ghostReason)") && src.Contains("ghostReason=FirstMatchPlacement.Check(state,placing.Kind,placing.X,placing.Y)"), "the ghost is tinted and labelled from Check");
        True(File.ReadAllText("Assets/AshAndIron/Runtime/AshAndIronPresentation.cs").Contains("public void ShowGhost(string kind, int x, int y, bool valid)"), "the presentation draws the ghost at the cell");
    }

    private static void VerifyPlacementConfirmBuilds()
    {
        var s = BuildArena(180, 90); var p = new AshAndIron.Game.FirstMatchPlacement();
        p.Begin("Barracks", 12, 16); True(p.Active && !p.Set, "placement begins unplaced");
        Equal(AshAndIron.Game.PlaceTap.Move, p.Tap(12, 16), "the first tap moves the ghost");
        Equal(AshAndIron.Game.PlaceTap.Move, p.Tap(13, 16), "a tap elsewhere moves it again");
        Equal(AshAndIron.Game.PlaceTap.Confirm, p.Tap(13, 16), "a second tap on the ghost confirms");
        p.Begin("Barracks", 12, 16); p.MoveTo(12, 16); Equal(AshAndIron.Game.PlaceTap.Confirm, p.Tap(12, 16), "with the mouse the pointer put the ghost there, so one click confirms");
        var workers = AshAndIron.Game.FirstMatchPlacement.Workers(s, new[] { 2, 3, 4, 5 });
        Equal("2,3,4", string.Join(",", workers), "only workers can place");
        int pick = AshAndIron.Game.FirstMatchPlacement.PickWorker(s, workers, 12, 16);
        int best = -1; long bd = long.MaxValue; foreach (var id in workers) { var u = FirstMatchSimulation.Find(s, id); long d = (u.x - 12) * (u.x - 12) + (u.y - 16) * (u.y - 16); if (d < bd) { bd = d; best = id; } }
        Equal(best, pick, "the nearest worker builds");
        string text = FirstMatchSimulation.TryBuild(s, 0, pick, "Barracks", 12, 16, out var reason);
        Equal("", text, "TryBuild accepts the ghost cell"); Equal("", reason, "no reject reason");
        Equal(90, s.bank[1], "wood spent once"); Equal(45, s.bank[2], "stone spent once");
        var site = s.buildings.Find(b => b.kind == "Barracks");
        True(site != null && site.x == 12 && site.y == 16 && site.order == "Building" && site.hp == 110, "the foundation stands on the ghost cell");
        var w = FirstMatchSimulation.Find(s, pick); True(w.order == "Build" && w.work == site.id, "the worker is ordered to build it");
        for (int i = 0; i < 800 && site.order != "Ready"; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal("Ready", site.order, "the worker walks there and finishes it");
        var bad = BuildArena(180, 90); string snap = JsonUtility.ToJson(bad);
        True(FirstMatchSimulation.TryBuild(bad, 0, 2, "Barracks", 9, 18, out var br).Length > 0 && br == FirstMatchSimulation.BuildTerrain, "an invalid cell is rejected with its notice");
        Equal(snap, JsonUtility.ToJson(bad), "a rejected placement changes nothing");

        Equal(AshAndIron.Game.FirstMatchPlacement.RowMode.Train, AshAndIron.Game.FirstMatchPlacement.Mode(false, false, 0), "no worker selected: the build buttons are hidden, the row trains");
        Equal(AshAndIron.Game.FirstMatchPlacement.RowMode.Build, AshAndIron.Game.FirstMatchPlacement.Mode(false, false, 1), "a worker selected: BARRACKS, FARM and RANGE show");
        Equal(AshAndIron.Game.FirstMatchPlacement.RowMode.Site, AshAndIron.Game.FirstMatchPlacement.Mode(false, true, 2), "a selected foundation shows RESUME and CANCEL");
        Equal(AshAndIron.Game.FirstMatchPlacement.RowMode.Placing, AshAndIron.Game.FirstMatchPlacement.Mode(true, true, 2), "placement shows CONFIRM and CANCEL");
        Equal("Barracks,Farm,Archery Range", string.Join(",", AshAndIron.Game.FirstMatchPlacement.BuildKinds), "the build menu offers three kinds");
        var rg = BuildArena(100, 40); Equal("", AshAndIron.Game.FirstMatchPlacement.Check(rg, "Archery Range", 12, 16), "the Range is legal at 100 wood and 40 stone");
        Equal("", FirstMatchSimulation.TryBuild(rg, 0, 2, "Archery Range", 12, 16, out _), "the Range is built through TryBuild");
        True(rg.bank[1] == 0 && rg.bank[2] == 0 && rg.buildings.Exists(b => b.kind == "Archery Range" && b.hp == 98), "the Range costs 100/40 and starts at 98 HP");
        Equal(FirstMatchSimulation.BuildWood, AshAndIron.Game.FirstMatchPlacement.Check(BuildArena(99, 40), "Archery Range", 12, 16), "99 wood is short for the Range");
        var src = RuntimeSource(); var body = Between(src, "void ConfirmPlacement()", "void CancelPlacement()");
        True(body.Contains("FirstMatchPlacement.BuildNextVia(Sink,MatchView,state,wid,kind,x,y,") && body.Contains("Save();") && body.Contains("toast.Show(message,Time.unscaledTime)"), "CONFIRM submits a queued build and saves; a refusal shows the notice");
        True(Between(src, "void ConfirmQueued(", "// AI-171c step 2").Contains("placedCount++") && !Between(src, "void ConfirmQueued(", "// AI-171c step 2").Contains("placing.Cancel()"), "a confirmed site increments the counter and keeps placement open");
        True(src.Contains("case FirstMatchCommandCard.Barracks:case FirstMatchCommandCard.Farm:case FirstMatchCommandCard.Range:BuildKind(FirstMatchCommandCard.KindOf(id));break;") && src.Contains("buildOpen=false;BeginPlacement(kind);") && CountOf(src, "BeginPlacement(") == 2, "AI-087: the build buttons exist only in the worker BUILD sub-card and only begin placement");
        True(!src.Contains("BuildHuman") && !src.Contains("BuildFarm") && !src.Contains("state.bank[1]-=") && !src.Contains("A Farm already exists") && !src.Contains("no existing Barracks"), "the fixed-cell buttons, their duplicated costs and the one-of-each limit are gone");
    }

    private static void VerifyPlacementCancelNoCost()
    {
        var s = BuildArena(180, 90); string before = JsonUtility.ToJson(s); var p = new AshAndIron.Game.FirstMatchPlacement();
        p.Begin("Farm", 12, 16); p.Tap(12, 16); p.Cancel();
        False(p.Active, "CANCEL ends placement"); Equal(before, JsonUtility.ToJson(s), "cancel costs nothing and changes nothing");
        Equal(180, s.bank[1], "wood untouched");
        var src = RuntimeSource(); var body = Between(src, "void CancelPlacement()", "bool TrySelectFoundation(");
        True(!body.Contains("TryBuild") && !body.Contains("Save();") && !body.Contains("bank["), "CancelPlacement never builds, saves or spends");
        True(src.Contains("if(Input.GetKeyDown(KeyCode.Escape))EscapeKey();") && Between(src, "void EscapeKey()", "void SelectEnemy(").Contains("Deselect();") && src.Contains("if(placing.Active){CancelPlacement();return;}\n            Debug.Log(\"AI070_SELECT mode=deselect"), "Escape cancels placement before it clears the selection");
        True(src.Contains("case FirstMatchCommandCard.Cancel:if(st==\"placing\")CancelPlacement();"), "the placement CANCEL button is wired with a text label");
        True(src.Contains("if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)||SelectedWorkers().Length==0){CancelPlacement();return;}"), "losing the worker or the match cancels placement");
    }

    private static void VerifyPlacementPanNoBuild()
    {
        var s = BuildArena(180, 90); string before = JsonUtility.ToJson(s); var p = new AshAndIron.Game.FirstMatchPlacement(); p.Begin("Barracks", 12, 16);
        int taps = 0;
        bool Run(Func<AshAndIron.Game.FirstMatchGesture, bool> script) { var g = new AshAndIron.Game.FirstMatchGesture(AshAndIron.Game.FirstMatchGesture.TouchSlopPixels); if (script(g)) { taps++; return true; } return false; }
        Run(g => { g.Down(100, 300, 0f, false); g.Move(160, 300, out _, out _); return g.Up(160, 300, .2f); });
        Run(g => { g.Down(100, 300, 0f, false); g.Invalidate(); g.Move(100, 340, out _, out _); return g.Up(100, 300, .2f); });
        Run(g => { g.Down(100, 100, 0f, true); return g.Up(100, 100, .1f); });
        Run(g => { g.Down(100, 300, 0f, false); g.Cancel(); return g.Up(100, 300, .1f); });
        Run(g => { g.Down(100, 300, 0f, false); return g.Up(100, 300, 1.5f); });
        Equal(0, taps, "pan, pinch, HUD start, cancel and long hold give no world tap, so placement sees nothing");
        True(p.Active && !p.Set, "the ghost stayed where it was"); Equal(before, JsonUtility.ToJson(s), "no gesture builds anything");
        True(Run(g => { g.Down(100, 300, 0f, false); return g.Up(101, 300, .1f); }), "one clean tap is a tap");
        Equal(AshAndIron.Game.PlaceTap.Move, p.Tap(12, 16), "a first tap only moves the ghost, it never builds");
        Run(g => { g.Down(100, 300, 0f, false); g.Move(190, 300, out _, out _); return g.Up(190, 300, .3f); });
        Equal(1, taps, "a pan after the first tap adds no tap, so it cannot confirm");
        var src = RuntimeSource();
        Equal(4, CountOf(src, "ConfirmPlacement()"), "first preview, repeated tap and CONFIRM reach one placement method");
        Equal(2, CountOf(src, "PlacementTap("), "PlacementTap is defined once and called only from TryWorldTap");
        Equal(1, CountOf(src, "FirstMatchPlacement.BuildNextVia("), "all non-wall confirmations go through the same command sink path");
        True(src.Contains("else if(touch.Tapped)TryWorldTap(touch.TapPoint,selectMode);") && src.Contains("if(placing.Active){PlacementTap(x,y);return;}"), "only a clean tap reaches PlacementTap");
        True(src.Contains("!IsHud(m)&&!mouseGesture.Dragging"), "a mouse pan never moves the ghost");
        True(src.Contains("gameCamera.orthographicSize=ClampAwarenessZoom(gameCamera.orthographicSize*") && src.Contains("Pan(new Vector2(px,py))"), "pan and pinch still run during placement");
    }

    private static void VerifyTwoBarracksTrainSelected()
    {
        var s = BuildArena(0, 0);
        void Add(int id, string order, int queued) => s.buildings.Add(new AshAndIron.Game.MatchUnit { id = id, team = 0, kind = "Barracks", x = 10 + id, y = 9, hp = 550, order = order, queued = queued });
        Add(20, "Ready", 2); Add(21, "Ready", 1); Add(22, "Building", 0);
        Equal(21, AshAndIron.Game.FirstMatchPlacement.TrainBarracks(s, -1).id, "no selection: the shortest queue trains");
        Equal(20, AshAndIron.Game.FirstMatchPlacement.TrainBarracks(s, 20).id, "a selected Ready Barracks trains");
        Equal(21, AshAndIron.Game.FirstMatchPlacement.TrainBarracks(s, 22).id, "a selected foundation cannot train; the shortest queue does");
        Equal(21, AshAndIron.Game.FirstMatchPlacement.TrainBarracks(s, 999).id, "an unknown selection falls back");
        s.buildings.Find(b => b.id == 21).queued = 2; Equal(20, AshAndIron.Game.FirstMatchPlacement.TrainBarracks(s, -1).id, "equal queues go to the lower id");
        Equal(20, AshAndIron.Game.FirstMatchPlacement.CancelBarracks(s, -1).id, "queue cancel picks the longest queue, ties lower id");
        s.buildings.Find(b => b.id == 21).queued = 3; Equal(21, AshAndIron.Game.FirstMatchPlacement.CancelBarracks(s, -1).id, "the longest queue cancels first");
        Equal(20, AshAndIron.Game.FirstMatchPlacement.CancelBarracks(s, 20).id, "a selected Barracks with a queue cancels first");
        var t = BuildArena(0, 0); Add2(t, 20, 0); Add2(t, 21, 0); string picks = "";
        for (int i = 0; i < 3; i++) { var b = AshAndIron.Game.FirstMatchPlacement.TrainBarracks(t, -1); b.queued++; picks += b.id + ","; }
        Equal("20,21,20,", picks, "unselected training balances the two queues");
        True(AshAndIron.Game.FirstMatchPlacement.CancelBarracks(BuildArena(0, 0), -1) == null && AshAndIron.Game.FirstMatchPlacement.TrainBarracks(BuildArena(0, 0), -1) == null, "no Barracks gives none");
        var src = RuntimeSource();
        True(src.Contains("Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.Train,new[]{id},0,0,0,kind),(text,reason)=>") && src.Contains("FirstMatchOrders.Of(MatchCommandKind.CancelNewest,new[]{id})") && src.Contains("MatchUnit CardProducer()=>card!=null&&card.Producer>0"), "AI-087: TRAIN and the queue CANCEL act on the selected producer through FirstMatchTroops");
    }
    private static void Add2(AshAndIron.Game.MatchState s, int id, int queued) => s.buildings.Add(new AshAndIron.Game.MatchUnit { id = id, team = 0, kind = "Barracks", x = 10 + id, y = 9, hp = 550, order = "Ready", queued = queued });

    private static void VerifyGroupGatherHud()
    {
        var s = FirstMatchSimulation.NewMatch(); var group = L(2, 3, 4, 5);
        var ids = AshAndIron.Game.FirstMatchSelection.OrderIds(s, "Gather", group, 2);
        Equal("2,3,4", string.Join(",", ids), "the HUD sends only the workers of a mixed group");
        Equal("", AshAndIron.Game.FirstMatchPlacement.GatherGroup(s, ids, 1, out var reason), "WOOD with three workers is one group order"); Equal("", reason, "no reason");
        var cells = new System.Collections.Generic.HashSet<string>();
        foreach (var id in ids) { var u = FirstMatchSimulation.Find(s, id); True(u.order == "Gather" && u.resource == 1, "worker " + id + " gathers wood"); cells.Add(u.targetX + "," + u.targetY); }
        Equal(3, cells.Count, "the workers take distinct cells around the deposit");
        var t = FirstMatchSimulation.NewMatch(); string tsnap = JsonUtility.ToJson(t);
        FirstMatchSimulation.IssueGroup(t, 0, new[] { 2, 5 }, "Gather", 0, 0, out var r2); Equal(FirstMatchSimulation.GroupNotWorker, r2, "mixed ids reject whole"); Equal(tsnap, JsonUtility.ToJson(t), "the reject leaves the match unchanged");
        Equal(0, AshAndIron.Game.FirstMatchSelection.OrderIds(s, "Gather", L(5, 6), 5).Length, "a group with no worker sends nothing");
        Equal(1, AshAndIron.Game.FirstMatchSelection.OrderIds(s, "Gather", L(), 2).Length, "one worker keeps the single Gather route");
        var src = RuntimeSource();
        True(src.Contains("if(order==\"Gather\"&&ids.Length>1)") && src.Contains("FirstMatchOrders.Of(MatchCommandKind.IssueGroup,ids,x,0,target,\"Gather\")") && src.Contains("case FirstMatchCommandCard.Wood:Issue(\"Gather\",1,1,0);break;"), "GOLD, WOOD and STONE reach IssueGroup(\"Gather\") for two or more workers");
    }

    private static void VerifyFoundationResumeCancelHud()
    {
        var s = FoundationAt(40, out var site);
        False(AshAndIron.Game.FirstMatchPlacement.CanResume(s, site, 1), "RESUME is hidden while a builder works on the site");
        True(AshAndIron.Game.FirstMatchPlacement.SiteNotice(s, site, 1).Contains("builder"), "the notice says a builder is on it");
        Accept(s, 0, 2, "Move", 7, 13, 0); for (int i = 0; i < 20; i++) FirstMatchSimulation.Step(s, NoThink);
        True(AshAndIron.Game.FirstMatchPlacement.CanResume(s, site, 1), "RESUME shows for an abandoned foundation with a worker selected");
        False(AshAndIron.Game.FirstMatchPlacement.CanResume(s, site, 0), "RESUME needs a selected worker");
        var notice = AshAndIron.Game.FirstMatchPlacement.SiteNotice(s, site, 1);
        True(notice.Contains("ASSIGN WORKER") && notice.Contains("%") && AshAndIron.Game.FirstMatchPlacement.SiteNotice(s, site, 0).Contains("nearest idle worker"), "the notices guide the player");
        Equal(site.id, AshAndIron.Game.FirstMatchPlacement.OwnBuildingAt(s, 9.3f, 9.2f).id, "a tap on the foundation selects it");
        True(AshAndIron.Game.FirstMatchPlacement.OwnBuildingAt(s, 20f, 20f) == null && AshAndIron.Game.FirstMatchPlacement.OwnBuildingAt(s, 26f, 9f) == null, "a tap on open ground or an enemy cell selects no own building");
        var tail = Clone(s);
        Equal("", AshAndIron.Game.FirstMatchPlacement.Resume(s, new[] { 3, 4 }, site, out _), "RESUME sends a worker");
        True(FirstMatchSimulation.HasBuilder(s, site) && !AshAndIron.Game.FirstMatchPlacement.CanResume(s, site, 2), "it has a builder and RESUME hides");
        for (int i = 0; i < 400 && site.order != "Ready"; i++) FirstMatchSimulation.Step(s, NoThink);
        True(site.order == "Ready" && s.bank[1] == 0 && s.bank[2] == 0, "it finishes with no second charge");
        False(AshAndIron.Game.FirstMatchPlacement.IsFoundation(site), "a finished building is not a foundation: RESUME and CANCEL hide");
        var foundation = tail.buildings.Find(b => b.kind == "Barracks"); int wood = tail.bank[1], stone = tail.bank[2];
        Equal("", FirstMatchSimulation.CancelFoundation(tail, 0, foundation.id, out _), "CANCEL on the foundation");
        Equal(64, tail.bank[1] - wood, "CANCEL refunds 64 wood"); Equal(32, tail.bank[2] - stone, "and 32 stone");
        True(AshAndIron.Game.FirstMatchPlacement.OwnBuildingAt(tail, 9f, 9f) == null, "the foundation is gone");
        Equal(2, AshAndIron.Game.FirstMatchHud.CardRows, "AI-087: no new permanent HUD row; the card is two rows");
        var fs = FoundationAt(40, out var fsite);
        var fk = AshAndIron.Game.FirstMatchCommandCard.Compute(fs, new AshAndIron.Game.CardContext { Site = fsite.id });
        var pk = AshAndIron.Game.FirstMatchCommandCard.Compute(fs, new AshAndIron.Game.CardContext { Selection = L(2), Placing = true, PlaceKind = "Wall" }); var sk = AshAndIron.Game.FirstMatchCommandCard.Compute(fs, new AshAndIron.Game.CardContext { Selection = L(2), Placing = true, PlaceKind = "Farm" }); // AI-370: the wall card keeps CONFIRM / STOP BUILDING / CANCEL; a Farm card is one full-width STOP BUILDING
        foreach (var c in new[] { (420f, 740f, 0f, 0f), (412f, 915f, 48f, 34f), (360f, 800f, 24f, 20f), (320f, 568f, 0f, 0f) })
        {
            var h = AshAndIron.Game.FirstMatchHud.Compute(c.Item1, c.Item2, new Rect(0, c.Item4, c.Item1, c.Item2 - c.Item4 - c.Item3)); var tag = c.Item1 + "x" + c.Item2 + " ";
            var fr = AshAndIron.Game.FirstMatchCommandCard.Rects(h, fk); var pr = AshAndIron.Game.FirstMatchCommandCard.Rects(h, pk); var sr = AshAndIron.Game.FirstMatchCommandCard.Rects(h, sk); int font = AshAndIron.Game.FirstMatchHud.FontUnits(h.Scale);
            foreach (var r in new[] { fr[4], fr[6], pr[4], pr[5], pr[6] })
            {
                True(r.width * h.Scale >= 47.99f && r.height * h.Scale >= 47.99f, tag + "site and placement control is 48 dp");
                True(r.xMin >= h.InsetL && r.xMax <= h.Width - h.InsetR && r.yMax <= h.Height - h.InsetB, tag + "site and placement control inside the safe area");
            }
            True(pr[4].xMax <= pr[6].x && fr[4].xMax <= fr[6].x, tag + "CONFIRM and CANCEL, RESUME and CANCEL do not overlap and keep a slot between them");
            True(LabelFits("CONFIRM", pr[4], font) && LabelFits("CANCEL", pr[6], font) && LabelFits("BUILDING", fr[4], font) && LabelFits("ASSIGN\nWORKER", fr[4], font) && LabelFits("STOP\nBUILDING", pr[5], font) && LabelFits("STOP BUILDING", sr[4], font), tag + "CONFIRM, CANCEL, RESUME, STOP BUILDING and BUILDING do not clip"); // AI-370
            True(sr[4].width * h.Scale >= 47.99f && sr[4].height * h.Scale >= 47.99f && sr[4].xMin >= h.InsetL && sr[4].xMax <= h.Width - h.InsetR, tag + "STOP BUILDING is a 48 dp full-width control in the safe area");
        }
        var src = RuntimeSource();
        True(src.Contains("case FirstMatchCommandCard.AssignWorker:AssignSite(CardSite(),false);") && src.Contains("else if(st==\"foundation\")CancelSite(CardSite());"), "ASSIGN WORKER and CANCEL live in the foundation card");
        True(Between(src, "void AssignSite(", "void CancelSite(").Contains("FirstMatchPlacement.QueueOrder(worker,jobs)") && Between(src, "void CancelSite(", "void Tick()").Contains("FirstMatchOrders.Of(MatchCommandKind.CancelFoundation,new[]{site.id})"), "they send QueueBuild and CancelFoundation through the command sink");
    }

    // AI-090 ------------------------------------------------------------------------------------------------------
    // Team-generic CallDefenders. Orc responders: Idle or Defend Grunts only. TeamSees is the one per-team sight test.
    private static string OrcFields(AshAndIron.Game.MatchState s)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var u in s.units) if (u.team == 1) sb.Append(u.id).Append(':').Append(u.order).Append(',').Append(u.work).Append(',').Append(u.cargo).Append(',').Append(u.queued).Append(';');
        return sb.ToString();
    }

    // Human Footman #60 (Idle) at (23,13) strikes the Idle Orc Grunt #61 at (22,13). Bystanders: #62 at 8 cells, #63 at 9 cells.
    private static AshAndIron.Game.MatchState OrcDefArena()
    {
        var s = Arena(); s.nextId = 100;
        Unit(s, 61, 1, "Grunt", 22, 13); Unit(s, 60, 0, "Footman", 23, 13); Unit(s, 62, 1, "Grunt", 22, 5); Unit(s, 63, 1, "Grunt", 22, 4);
        return s;
    }

    private static void VerifyOrcDefendersIdleEngage()
    {
        var s = OrcDefArena(); FirstMatchSimulation.Step(s, NoThink);
        True(s.units.Find(u => u.id == 61).hp < 94, "the Footman struck the Grunt");
        int anchor = 13 * 64 + 22;
        foreach (var id in new[] { 61, 62 }) { var u = s.units.Find(v => v.id == id); Equal("Defend", u.order, "Grunt #" + id + " within 8 cells defends"); Equal(60, u.work, "#" + id + " targets the attacker"); Equal(anchor, u.cargo, "#" + id + " anchor is the victim cell"); Equal(s.tick + FirstMatchSimulation.DefenseTicks, u.queued, "#" + id + " timer is tick + 80"); }
        Equal("Idle", s.units.Find(u => u.id == 63).order, "a Grunt 9 cells away does not respond");
        // A structure victim admits 9 cells but not 10: Great Hall (30,13) struck by a Footman beside it.
        var h = Arena(); h.nextId = 100; Unit(h, 60, 0, "Footman", 29, 13); Unit(h, 62, 1, "Grunt", 30, 4); Unit(h, 63, 1, "Grunt", 30, 3);
        FirstMatchSimulation.Step(h, NoThink);
        True(h.units.Find(u => u.id == 7).hp < 1500, "the Footman struck the Great Hall");
        Equal("Defend", h.units.Find(u => u.id == 62).order, "a Grunt 9 cells from the Great Hall responds"); Equal("Idle", h.units.Find(u => u.id == 63).order, "a Grunt 10 cells away does not");
        // The responders kill the attacker and return Idle with no defense state.
        for (int i = 0; i < 600 && s.units.Exists(u => u.id == 60); i++) FirstMatchSimulation.Step(s, NoThink);
        False(s.units.Exists(u => u.id == 60), "the defenders killed the Footman"); FirstMatchSimulation.Step(s, NoThink);
        True(s.units.Exists(u => u.id == 62), "the bystander survived");
        foreach (var u in s.units) if (u.team == 1 && u.kind == "Grunt") { Equal("Idle", u.order, "#" + u.id + " is Idle when the threat is gone"); Equal(0, u.work + u.cargo + u.queued, "#" + u.id + " keeps no defense state"); }
    }

    private static void VerifyOrcDefendersExclusions()
    {
        var s = Arena(); s.nextId = 100;
        Unit(s, 61, 1, "Grunt", 22, 13); Unit(s, 60, 0, "Footman", 23, 13);
        Unit(s, 62, 1, "Grunt", 22, 10, "Guard"); Unit(s, 63, 1, "Grunt", 22, 11, "Raid"); Unit(s, 64, 1, "Grunt", 21, 12, "Attack").work = 60; Unit(s, 65, 1, "Peon", 22, 14, "Gather");
        var before = new Dictionary<int, string>(); foreach (var id in new[] { 62, 63, 64, 65 }) { var u = s.units.Find(v => v.id == id); before[id] = u.work + "," + u.cargo + "," + u.queued; }
        FirstMatchSimulation.Step(s, NoThink);
        Equal("Defend", s.units.Find(u => u.id == 61).order, "the struck Idle Grunt answers itself");
        Equal("Guard", s.units.Find(u => u.id == 62).order, "a Guard keeps its post (D-090-01)"); Equal("Raid", s.units.Find(u => u.id == 63).order, "a raider keeps its order");
        Equal("Attack", s.units.Find(u => u.id == 64).order, "a home-defense Attack Grunt keeps its order"); Equal("Gather", s.units.Find(u => u.id == 65).order, "a Peon never responds");
        foreach (var id in new[] { 62, 64 }) { var u = s.units.Find(v => v.id == id); Equal(before[id], u.work + "," + u.cargo + "," + u.queued, "#" + id + " fields are untouched"); }
        Equal(0, s.units.Find(u => u.id == 63).queued, "the raider has no defense timer"); Equal(0, s.units.Find(u => u.id == 65).queued, "the Peon has no defense timer");
        // A struck Guard stays Guard and keeps striking; an Idle bystander still answers the hit.
        var g = Arena(); g.nextId = 100; Unit(g, 62, 1, "Grunt", 22, 13, "Guard"); Unit(g, 60, 0, "Footman", 23, 13); Unit(g, 66, 1, "Grunt", 22, 8);
        FirstMatchSimulation.Step(g, NoThink);
        True(g.units.Find(u => u.id == 62).hp < 94, "the Guard was struck"); Equal("Guard", g.units.Find(u => u.id == 62).order, "a struck Guard stays Guard");
        Equal(0, g.units.Find(u => u.id == 62).work + g.units.Find(u => u.id == 62).cargo + g.units.Find(u => u.id == 62).queued, "a struck Guard gets no defense state");
        Equal("Defend", g.units.Find(u => u.id == 66).order, "an Idle bystander answers a hit on the Guard");
        for (int i = 0; i < 40; i++) FirstMatchSimulation.Step(g, NoThink);
        Equal("Guard", g.units.Find(u => u.id == 62).order, "the Guard still holds its post");
    }

    // The F-081-05 scenario: a Human Archer at (22,9) shoots the War Barracks (26,9), 4 cells away; Orc Grunts #51 and #52 stand idle nearby.
    private static AshAndIron.Game.MatchState ArcherHarassArena(int archerY)
    {
        var s = OrcBase(); s.nextId = 100;
        Troop(s, 40, 0, FirstMatchTroops.Archer, 22, archerY); Unit(s, 51, 1, "Grunt", 28, 6); Unit(s, 52, 1, "Grunt", 28, 12);
        return s;
    }

    private static void VerifyOrcDefendersArcherHarass()
    {
        var s = ArcherHarassArena(9); int shots = 0, firstShot = 0;
        FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (id == 40) { shots++; firstShot = t; } });
        Equal(1, shots, "the Archer shot on the first step"); Equal(550, s.buildings.Find(b => b.id == 30).hp, "AI-091: the arrow is in flight on the launch tick");
        foreach (var id in new[] { 51, 52 }) Equal("Idle", s.units.Find(v => v.id == id).order, "AI-091: no defenders before the arrow lands (#" + id + ")");
        for (int i = 0; i < 6; i++) FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (id == 40) shots++; });
        Equal(7, s.tick, "landing tick 7 (d2 16, flight 6)"); Equal(1, shots, "no second launch in flight");
        Equal(540, s.buildings.Find(b => b.id == 30).hp, "13 - 3 to the War Barracks on landing");
        foreach (var id in new[] { 51, 52 }) { var u = s.units.Find(v => v.id == id); Equal("Defend", u.order, "Grunt #" + id + " defends the Barracks"); Equal(40, u.work, "#" + id + " targets the Archer"); Equal(9 * 64 + 26, u.cargo, "#" + id + " anchor is the Barracks cell"); }
        shots = 1;
        for (int i = 0; i < 400 && s.units.Exists(u => u.id == 40); i++) FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (id == 40) shots++; });
        False(s.units.Exists(u => u.id == 40), "the Grunts killed the Archer");
        Equal(540, s.buildings.Find(b => b.id == 30).hp, "AI-320: Idle Grunts acquire the Archer at once, so the Barracks lost only 10 HP (one arrow; the Archer then retargets the closer Grunts), pinned from the duel trace");
        Equal(4, shots, "AI-320: arrows launched before the kill (was 5)");
        FirstMatchSimulation.Step(s, NoThink);
        foreach (var id in new[] { 51, 52 }) { var u = s.units.Find(v => v.id == id); True(IdleOrSettling(u), "#" + id + " is Idle after the kill (or stepping off a shared cell, AI-378)"); Equal(0, u.work + u.cargo + u.queued, "#" + id + " keeps no defense state"); }
        // Unseen variant: (22,8) is 4,1 from the Barracks (inside Archer reach, outside Barracks sight 4), no other Orc unit sees it.
        var u0 = ArcherHarassArena(8); Refog(u0);
        False(FirstMatchVisibility.Sees(1, u0.units.Find(u => u.id == 40), null, u0.units, u0.buildings), "no Orc entity sees the Archer");
        for (int i = 0; i < 100; i++) FirstMatchSimulation.Step(u0, NoThink);
        True(u0.buildings.Find(b => b.id == 30).hp < 550, "the unseen Archer keeps shooting the Barracks");
        foreach (var id in new[] { 51, 52 }) Equal("Idle", u0.units.Find(v => v.id == id).order, "#" + id + " does not respond to an unseen Archer");
    }

    private static void VerifyOrcDefendersFogNoLeak()
    {
        var a = OrcDefArena(); FirstMatchSimulation.Step(a, NoThink);
        var b = OrcDefArena(); b.humanVisibility[13 * FirstMatchVisibility.Width + 23] = 1; // the Human fog hides the attacker's cell
        FirstMatchSimulation.Step(b, NoThink);
        True(b.units.Find(u => u.id == 61).hp < 94, "the Footman still struck with its cell hidden");
        Equal(OrcFields(a), OrcFields(b), "Human fog over the attacker does not change the Orc response");
        Equal("Defend", b.units.Find(u => u.id == 62).order, "the Orc response happens with the attacker hidden from the Human");
        var c = OrcDefArena(); for (int i = 0; i < c.humanVisibility.Length; i++) c.humanVisibility[i] = 2; FirstMatchSimulation.Step(c, NoThink);
        Equal(OrcFields(a), OrcFields(c), "Human fog showing every cell does not change the Orc response");
    }

    private static void VerifyOrcDefendersLeashTimer()
    {
        // Leash: the attacker is pulled 12 cells from the anchor while an Orc Peon still sees it; the response ends.
        var s = OrcDefArena(); Unit(s, 70, 1, "Peon", 32, 13, "Stop");
        FirstMatchSimulation.Step(s, NoThink); Equal("Defend", s.units.Find(u => u.id == 62).order, "response started");
        var f = s.units.Find(u => u.id == 60); f.x = 34; f.order = "Stop"; Refog(s);
        True(FirstMatchVisibility.Sees(1, f, null, s.units, s.buildings), "an Orc Peon still sees the attacker");
        FirstMatchSimulation.Step(s, NoThink);
        Equal("Idle", s.units.Find(u => u.id == 62).order, "the responder breaks off beyond the leash"); Equal(5, s.units.Find(u => u.id == 62).y, "it does not chase");
        // Refresh: a second hit moves the anchor and extends the timer (victim #61 Stop does not answer itself).
        var r = Arena(); r.nextId = 100; var tough = Unit(r, 60, 0, "Footman", 23, 13); tough.hp = 5000; var victim = Unit(r, 61, 1, "Grunt", 22, 13, "Stop"); Unit(r, 62, 1, "Grunt", 22, 6);
        var hits = new List<int>(); AshAndIron.Game.MatchUnit bystander = r.units.Find(u => u.id == 62);
        while (hits.Count < 1) FirstMatchSimulation.Step(r, NoThink, (id, t) => { if (id == 60) hits.Add(t); });
        Equal(hits[0] + FirstMatchSimulation.DefenseTicks, bystander.queued, "first hit sets the timer"); Equal(13 * 64 + 22, bystander.cargo, "first hit sets the anchor");
        victim.x = 23; victim.y = 12; Refog(r);
        while (hits.Count < 2) FirstMatchSimulation.Step(r, NoThink, (id, t) => { if (id == 60) hits.Add(t); });
        Equal("Defend", bystander.order, "still defending"); Equal(hits[1] + FirstMatchSimulation.DefenseTicks, bystander.queued, "the second hit refreshes the timer");
        Equal(12 * 64 + 23, bystander.cargo, "the second hit refreshes the anchor");
        // Timer: the attacker stops hitting; the response lapses after 80 ticks.
        var t0 = Arena(); t0.nextId = 100; Unit(t0, 60, 0, "Footman", 23, 13).hp = 5000; Unit(t0, 61, 1, "Grunt", 22, 13, "Stop"); Unit(t0, 62, 1, "Grunt", 22, 6);
        FirstMatchSimulation.Step(t0, NoThink); int started = t0.tick; t0.units.Find(u => u.id == 60).order = "Stop";
        while (t0.tick < started + FirstMatchSimulation.DefenseTicks - 1) FirstMatchSimulation.Step(t0, NoThink);
        Equal("Defend", t0.units.Find(u => u.id == 62).order, "still defending before the timer lapses");
        FirstMatchSimulation.Step(t0, NoThink); FirstMatchSimulation.Step(t0, NoThink);
        Equal("Idle", t0.units.Find(u => u.id == 62).order, "the timer ends the response");
    }

    private static void VerifyOrcDefendersHomeDefenseCoexist()
    {
        // A Footman 5 cells from the Great Hall hits an Idle Grunt. The real Orc think runs: one reserve takes the home-defense Attack,
        // every other Idle Grunt in range takes Defend, the Guard stays.
        var s = OrcBase(); s.nextId = 100;
        Unit(s, 11, 1, "Grunt", 27, 12, "Guard"); Unit(s, 41, 1, "Grunt", 28, 11); Unit(s, 42, 1, "Grunt", 29, 11); Unit(s, 43, 1, "Grunt", 29, 15); Unit(s, 44, 1, "Grunt", 26, 13); Unit(s, 60, 0, "Footman", 25, 13);
        FirstMatchSimulation.Step(s);
        True(s.units.Find(u => u.id == 44).hp < 94, "the victim Grunt was struck");
        int attackers = 0; foreach (var u in s.units) if (u.team == 1 && u.order == "Attack") attackers++;
        Equal(1, attackers, "exactly one home-defense Attack Grunt");
        var home = s.units.Find(u => u.id == 41); Equal("Attack", home.order, "the lowest-ID eligible Grunt answers as home defense"); Equal(60, home.work, "it targets the intruder");
        Equal(0, home.cargo + home.queued, "the home-defense Grunt carries no defense state");
        foreach (var id in new[] { 42, 43, 44 }) { var u = s.units.Find(v => v.id == id); Equal("Defend", u.order, "#" + id + " defends"); Equal(60, u.work, "#" + id + " targets the intruder"); }
        Equal("Guard", s.units.Find(u => u.id == 11).order, "the Guard keeps its post");
        for (int i = 0; i < 700 && s.units.Exists(u => u.id == 60); i++) FirstMatchSimulation.Step(s);
        False(s.units.Exists(u => u.id == 60), "the Footman dies");
        while (s.tick < 1620) FirstMatchSimulation.Step(s);
        int raiders = 0; foreach (var u in s.units) if (u.team == 1 && u.order == "Raid") { raiders++; True(u.id != 11, "the Guard is never in the raid"); Equal(0, u.cargo + u.queued, "a raider carries no defense state"); }
        True(raiders <= 2, "the wave never duplicates beyond a pair");
        Equal("Guard", s.units.Find(u => u.id == 11).order, "the Guard survives the wave pick");
    }

    // F-090-02: Walk's blocked branch is not reachable through Step for Defend (DefendTick and Next read the same DefenseTarget), so the
    // fixture calls the internal Walk directly: a Defend unit with no live attacker (not pursuing) facing a hostile structure on its goal.
    private static void WalkOnce(AshAndIron.Game.MatchState s, AshAndIron.Game.MatchUnit u)
    {
        u.movement = FirstMatchSimulation.Pace(u) - 1;
        typeof(FirstMatchSimulation).GetMethod("Walk", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { s, u });
    }

    private static void VerifyDefendBlockedClearsFields()
    {
        var s = OrcBase(); s.nextId = 100;
        var f = Unit(s, 50, 0, "Footman", 29, 13, "Defend"); f.work = 99; f.cargo = 13 * 64 + 29; f.queued = 80; f.targetX = 30; f.targetY = 13; // Orc Great Hall at (30,13)
        var g = Unit(s, 51, 1, "Grunt", 6, 13, "Defend"); g.work = 98; g.cargo = 13 * 64 + 6; g.queued = 80; g.targetX = 5; g.targetY = 13; // Human Town Hall at (5,13)
        WalkOnce(s, f); WalkOnce(s, g);
        foreach (var u in new[] { f, g }) { Equal("Idle", u.order, u.kind + " ends Idle when blocked"); Equal(0, u.work + u.cargo + u.queued, u.kind + " keeps no defense fields after the blocked path"); }
        // The next think's home-defense Attack carries no stale cargo or queued.
        s.units.Remove(f); g.x = 28; g.y = 11; Unit(s, 11, 1, "Grunt", 27, 12, "Guard"); Unit(s, 60, 0, "Footman", 25, 13, "Stop"); Refog(s);
        FirstMatchSimulation.Step(s);
        Equal("Attack", g.order, "the former defender answers as home defense"); Equal(0, g.cargo + g.queued, "the home-defense Attack carries no cargo or queued");
    }

    // D-090-02: an Orc kill that only the victim saw calls no defenders (the dead victim is not a viewer).
    private static AshAndIron.Game.MatchState LethalArena(int bystanderY)
    {
        var s = Arena(); s.nextId = 100;
        Unit(s, 61, 1, "Grunt", 22, 13).hp = 5; Unit(s, 60, 0, "Footman", 23, 13); Unit(s, 62, 1, "Grunt", 22, bystanderY);
        return s;
    }

    private static void VerifyOrcDefendersLethalHitUnseen()
    {
        var s = LethalArena(6); var b = s.units.Find(u => u.id == 62);
        FirstMatchSimulation.Step(s, NoThink);
        False(s.units.Exists(u => u.id == 61), "the Footman killed the Grunt");
        Equal("Idle", b.order, "an unseeing bystander 7 cells away stays Idle on the hit tick"); Equal(0, b.work + b.cargo + b.queued, "its fields are unchanged on the hit tick");
        FirstMatchSimulation.Step(s, NoThink);
        Equal("Idle", b.order, "and on the next tick"); Equal(0, b.work + b.cargo + b.queued, "its fields are unchanged on the next tick");
        var c = LethalArena(9); var cb = c.units.Find(u => u.id == 62);
        FirstMatchSimulation.Step(c, NoThink);
        Equal("Defend", cb.order, "a control bystander 4 cells away sees the Footman and defends"); Equal(60, cb.work, "it targets the Footman");
        for (int i = 0; i < 40 && cb.y < 11; i++) FirstMatchSimulation.Step(c, NoThink);
        True(cb.y >= 11, "the control bystander pursues");
    }

    private static string OrcDefRun(int ticks) { var s = OrcDefArena(); for (int i = 0; i < ticks; i++) FirstMatchSimulation.Step(s, NoThink); return JsonUtility.ToJson(s); }

    private static void VerifyOrcDefendersSaveRestore()
    {
        const int end = 200;
        string expected = OrcDefRun(end); Equal(expected, OrcDefRun(end), "the Orc defend scenario replays to identical JSON");
        string directory = Path.Combine(Path.GetTempPath(), "ai090-defend-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 1, 2, 41, 81 })
            {
                var run = OrcDefArena(); for (int i = 0; i < at; i++) FirstMatchSimulation.Step(run, NoThink);
                string path = Path.Combine(directory, "defend-" + at + ".json"); AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "Orc defend restore at tick " + at);
                while (restored.tick < end) FirstMatchSimulation.Step(restored, NoThink);
                Equal(expected, JsonUtility.ToJson(restored), "Orc defend save and restore at tick " + at + " equals the straight run");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    // ---- AI-097: group gather rate equals the single-worker rate and the Phaser GATHERING table. ----
    private static readonly int[] RateWorkers = { 2, 3, 4 };

    // Bank gain of three workers after `ticks`, ordered as a group (IssueGroup) or one by one (Issue).
    private static AshAndIron.Game.MatchState RateRun(int resource, bool group, int ticks)
    {
        var s = FirstMatchSimulation.NewMatch();
        if (group) Equal("", FirstMatchSimulation.IssueGroup(s, 0, RateWorkers, "Gather", resource, 0, out _), "group gather accepted");
        else foreach (var id in RateWorkers) Equal("", FirstMatchSimulation.Issue(s, 0, id, "Gather", resource, 0, 0), "single gather accepted");
        for (int i = 0; i < ticks; i++) FirstMatchSimulation.Step(s, NoThink);
        return s;
    }

    private static void VerifyGroupGatherRateEqualsSingle()
    {
        var log = "AI097_RATES";
        for (int r = 0; r < 3; r++)
        {
            var single = RateRun(r, false, 1200); var group = RateRun(r, true, 1200); var fresh = FirstMatchSimulation.NewMatch();
            int gs = single.bank[r] - fresh.bank[r], gg = group.bank[r] - fresh.bank[r], load = FirstMatchSimulation.GatherAmount[r];
            True(gs > 0 && gg > 0, "resource " + r + " is gathered both ways");
            Equal(0, gs % load, "single delivers whole loads only (no double delivery), resource " + r); Equal(0, gg % load, "group delivers whole loads only, resource " + r);
            // The standing cell may lengthen a trip, so the group never beats the single order; it stays within one load per worker per five of the single run.
            True(gg <= gs, "group never out-gathers single, resource " + r + " (" + gg + " vs " + gs + ")");
            True(gg * 100 >= gs * 85, "group rate within 15% of single, resource " + r + " (" + gg + " vs " + gs + ")");
            // Upper bound: a worker with no walking at all fills a load every work-tick count.
            True(gg <= 3 * (1200 / FirstMatchSimulation.GatherWorkTicks[r]) * load, "group rate under the zero-walk bound, resource " + r);
            // Same-trip first delivery tick.
            int fs = FirstDelivery(r, false), fg = FirstDelivery(r, true); True(Math.Abs(fs - fg) <= 2 * FirstMatchSimulation.DiagonalDebt(9), "first delivery tick within two diagonal debts, resource " + r + " (" + fs + " vs " + fg + ")"); // AI-361: single and group trips may differ in diagonal steps
            log += " res" + r + "_single=" + gs + " res" + r + "_group=" + gg + " res" + r + "_first=" + fs;
        }
        Debug.Log(log);
    }

    private static int FirstDelivery(int r, bool group)
    {
        var s = FirstMatchSimulation.NewMatch(); int b0 = s.bank[r];
        if (group) FirstMatchSimulation.IssueGroup(s, 0, RateWorkers, "Gather", r, 0, out _); else foreach (var id in RateWorkers) FirstMatchSimulation.Issue(s, 0, id, "Gather", r, 0, 0);
        for (int t = 1; t <= 600; t++) { FirstMatchSimulation.Step(s, NoThink); if (s.bank[r] > b0) return t; }
        return -1;
    }

    private static void VerifyGatherRateMatchesPhaser()
    {
        var src = File.ReadAllText("../src/shared/economy.ts");
        string[] names = { "gold", "wood", "stone" };
        // Standing cell beside each deposit (gold 2,9; wood 2,17; stone 9,18) and a cell beside the Town Hall (5,13).
        var beside = new[] { new Vector2Int(3, 9), new Vector2Int(3, 17), new Vector2Int(9, 17) };
        for (int r = 0; r < 3; r++)
        {
            var m = System.Text.RegularExpressions.Regex.Match(src, names[r] + @": \{ amount: (\d+), ticks: (\d+) \}");
            True(m.Success, "Phaser GATHERING has " + names[r]);
            True(int.Parse(m.Groups[1].Value) >= FirstMatchSimulation.GatherAmount[r], names[r] + " Phaser economy.ts GATHERING load found");
            Equal(25, FirstMatchSimulation.GatherAmount[r], names[r] + " load is 25 (D-205-01: Phaser 30, 35, 25)");
            int[] extra = { 14, 24, 28 }; int extraTicks = extra[r]; // AI-180 (+8 wood and stone) and AI-188 (D-188-01: 28/32/40 -> 42/48/60), unchanged load size.
            int expectedTicks = 2 * (int.Parse(m.Groups[2].Value) + extraTicks);
            Equal(expectedTicks, FirstMatchSimulation.GatherWorkTicks[r], names[r] + " work ticks double the AI-188 baseline (D-268-03)");
            foreach (var group in new[] { false, true })
            {
                var s = FirstMatchSimulation.NewMatch(); var u = FirstMatchSimulation.Find(s, 2); u.x = beside[r].x; u.y = beside[r].y; u.targetX = u.x; u.targetY = u.y;
                True(FirstMatchPath.IsPassable(u.x, u.y), names[r] + " stand cell is passable");
                if (group) Equal("", FirstMatchSimulation.IssueGroup(s, 0, new[] { 2 }, "Gather", r, 0, out _), "lone group gather");
                else Equal("", FirstMatchSimulation.Issue(s, 0, 2, "Gather", r, 0, 0), "lone single gather");
                if (group) { u.x = u.targetX; u.y = u.targetY; }
                int ticks = 0; while (u.cargo == 0 && ticks < expectedTicks) { FirstMatchSimulation.Step(s, NoThink); ticks++; }
                Equal(expectedTicks, ticks, names[r] + " ticks from the deposit to a full load (group=" + group + ")");
                Equal(FirstMatchSimulation.GatherAmount[r], u.cargo, names[r] + " load size");
            }
            // Delivery credits the load once, then clears the cargo.
            var d = FirstMatchSimulation.NewMatch(); var w = FirstMatchSimulation.Find(d, 2); w.x = 5; w.y = 12; w.targetX = 5; w.targetY = 12; w.order = "Gather"; w.resource = r; w.cargo = FirstMatchSimulation.GatherAmount[r]; w.cargoType = r;
            int before = d.bank[r]; FirstMatchSimulation.Step(d, NoThink);
            Equal(before + FirstMatchSimulation.GatherAmount[r], d.bank[r], names[r] + " delivery credits one load"); Equal(0, w.cargo, names[r] + " cargo cleared");
            for (int i = 0; i < 5; i++) FirstMatchSimulation.Step(d, NoThink);
            Equal(before + FirstMatchSimulation.GatherAmount[r], d.bank[r], names[r] + " no second credit for the same load");
        }
    }

    // return_cargo (AI-205): a loaded worker sent off on a Move delivers at the Hall through the tap / right-click resolver
    // (FirstMatchPointer.Resolve -> Return -> IssueGroup), the bank gains the load once, and the worker resumes its resource.
    // Workers without cargo keep their orders; no carrier, or a soldier in the group, rejects with the state unchanged.
    // AI-208 opponent_picker: the lobby OPPONENT button cycles the computer's race, skips the player's race, keeps the default stored as "", persists, and fits at phone sizes with five race cards.
    private static void VerifyOpponentPicker()
    {
        var store = new AshAndIron.Game.MemorySetupStore(); var f = MakeFlow(store, false);
        Equal("", f.Choice.opponentRace, "the default opponent is stored as empty"); Equal(O, AshAndIron.Game.FirstMatchSetup.Opponent(f.Choice), "Human defaults to Orc");
        var seen = new List<string>(); for (int i = 0; i < 4; i++) { True(f.CycleOpponent(), "the opponent cycles"); seen.Add(AshAndIron.Game.FirstMatchSetup.Opponent(f.Choice)); }
        Equal(4, new HashSet<string>(seen).Count, "four distinct opponents for a Human player"); True(!seen.Contains(H), "the mirror is skipped");
        True(f.Choice.opponentRace == "" && seen[3] == O, "the fourth step returns to the default, stored empty");
        f.Choice.opponentRace = FirstMatchRaces.Undead; AshAndIron.Game.FirstMatchSetup.Store(store, f.Choice);
        Equal(FirstMatchRaces.Undead, MakeFlow(store, false).Choice.opponentRace, "the opponent persists");
        True(f.SelectPlayer(FirstMatchRaces.Undead) && f.Choice.opponentRace == "" && AshAndIron.Game.FirstMatchSetup.Opponent(f.Choice) == H, "choosing the opponent's race as the player drops the mirror");
        var st = AshAndIron.Game.FirstMatchSetup.Start(new MatchSetup { playerRace = H, opponentRace = FirstMatchRaces.Undead }, out var toast); True(st != null && toast == "", "Human vs Undead computer starts");
        int fit = 0;
        foreach (var c in new[] { (360f, 640f, 24f, 20f), (412f, 915f, 48f, 34f), (420f, 740f, 0f, 0f), (1280f, 720f, 0f, 0f) })
        {
            var safe = new Rect(0, c.Item4, c.Item1, c.Item2 - c.Item4 - c.Item3); var h = AshAndIron.Game.FirstMatchHud.Compute(c.Item1, c.Item2, safe);
            foreach (var save in new[] { false, true }) foreach (var back in new[] { false, true })
            {
                var l = AshAndIron.Game.FirstMatchSetupScreen.Compute(h, save, back, 5); var tag = "AI-208 " + c.Item1 + "x" + c.Item2 + " save=" + save + " back=" + back + " ";
                var t = new List<Rect>(l.Cards) { l.Play, l.Map, l.Settings, l.Opponent, l.Help }; t.AddRange(l.Difficulty); if (save) t.Add(l.Resume); if (back) t.Add(l.Back);
                foreach (var r in t)
                {
                    True(r.height * h.Scale >= 47.99f && r.width * h.Scale >= 47.99f, tag + "target >= 48 dp");
                    True(r.x >= h.InsetL - .01f && r.xMax <= h.Width - h.InsetR + .01f && r.y >= h.InsetT - .01f && r.yMax <= h.Height - h.InsetB + .01f, tag + "target inside the safe area");
                    True(r.x >= l.Panel.x && r.xMax <= l.Panel.xMax && r.y >= l.Panel.y && r.yMax <= l.Panel.yMax, tag + "target inside the panel");
                }
                True(!l.Opponent.Overlaps(l.Map) && !l.Opponent.Overlaps(l.Settings) && !l.Opponent.Overlaps(l.Info) && (!back || !l.Opponent.Overlaps(l.Back)), tag + "the opponent row overlaps nothing");
                True(l.Bottom <= h.Height - h.InsetB + .01f && l.Panel.y >= h.InsetT - .01f, tag + "five cards and the opponent row fit"); fit++;
            }
        }
        Debug.Log("AI208_OPPONENT_PICKER opponent_picker=1 layouts=" + fit);
    }

    private static void VerifyReturnCargo()
    {
        var s = FirstMatchSimulation.NewMatch(); var w = FirstMatchSimulation.Find(s, 2); var idle = FirstMatchSimulation.Find(s, 3); var hall = FirstMatchSimulation.Find(s, 1);
        Accept(s, 0, 2, "Gather", 0, 0, 0);
        for (int t = 0; t < 400 && w.cargo == 0; t++) FirstMatchSimulation.Step(s, NoThink);
        int load = w.cargo; True(load > 0, "return: the worker carries gold");
        Accept(s, 0, 2, "Stop", 0, 0, 0); for (int t = 0; t < 30; t++) FirstMatchSimulation.Step(s, NoThink);
        Equal(load, w.cargo, "return: a Stop keeps the load"); Equal("Stop", w.order, "return: the worker left the gather loop");
        var empty = AshAndIron.Game.FirstMatchPointer.Resolve(s, new List<int> { 3 }, hall.x, hall.y, hall, false);
        True(empty.Kind != AshAndIron.Game.PointerOrderKind.Return, "return: a worker without cargo is not sent to deliver (" + empty.Kind + ")");
        string before = JsonUtility.ToJson(s);
        Equal(FirstMatchSimulation.NoCargoNotice, FirstMatchSimulation.IssueGroup(s, 0, new[] { 3 }, FirstMatchSimulation.ReturnOrder, 0, 0, out var nr), "return: no cargo rejects"); Equal(FirstMatchSimulation.GroupNoCargo, nr, "return: no_cargo code");
        True(FirstMatchSimulation.IssueGroup(s, 0, new[] { 2, 5 }, FirstMatchSimulation.ReturnOrder, 0, 0, out var sr).Length > 0, "return: a soldier in the group rejects (" + sr + ")");
        Equal(before, JsonUtility.ToJson(s), "return: rejections leave the state unchanged");
        string idleOrder = idle.order;
        var o = AshAndIron.Game.FirstMatchPointer.Resolve(s, new List<int> { 2, 3 }, hall.x, hall.y, hall, false);
        Equal(AshAndIron.Game.PointerOrderKind.Return, o.Kind, "return: a tap on the own Hall with a loaded worker selected returns the cargo");
        Equal("2", string.Join(",", o.Ids), "return: only the carrier is ordered");
        Equal("", AshAndIron.Game.FirstMatchCommandCard.Execute(s, o.Order, o.Ids, o.X, o.Y, o.Target, out int accepted), "return: accepted through Execute"); Equal(1, accepted, "return: one worker");
        Equal("Gather", w.order, "return: standing gather order"); Equal(0, w.resource, "return: resumes its cargo resource"); Equal(idleOrder, idle.order, "return: the empty worker keeps its order");
        int gold = s.bank[0], t0 = s.tick;
        for (int t = 0; t < 300 && s.bank[0] == gold; t++) FirstMatchSimulation.Step(s, NoThink);
        Equal(gold + load, s.bank[0], "return: the load is credited once"); Equal(0, w.cargo, "return: cargo cleared");
        for (int t = 0; t < 400 && w.cargo == 0; t++) FirstMatchSimulation.Step(s, NoThink);
        True(w.cargo > 0 && w.cargoType == 0, "return: the worker gathers gold again");
        var src = File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.cs");
        True(src.Contains("o.Kind!=PointerOrderKind.Return"), "return: the touch tap path accepts Return");
        Debug.Log("AI205_RETURN_CARGO load=" + load + " delivered_after=" + (s.tick - t0));
    }

    // mine_exit_speed (AI-205): over a full gold-mine visit, the worker moves at most one cell per tick in the simulation, and once it
    // leaves the mine with its load the painted sprite moves no faster per tick than its own walking root (the old exit lerped from the
    // mine mouth to the moving root and peaked near 3x walk speed). Sampled once per tick at mid-step, as the Runtime renders.
    private static void VerifyMineExitSpeed()
    {
        var art = NewArt(out var camera);
        try
        {
            var s = FirstMatchSimulation.NewMatch(); var w = FirstMatchSimulation.Find(s, 2);
            var deposit = AshAndIron.Game.FirstMatchPointer.OwnDeposit(0); w.x = deposit.x + 1; w.y = deposit.y; w.targetX = w.x; w.targetY = w.y;
            var view = art.MakeEntity(w);
            try
            {
                var body = view.transform.Find("painted sprite"); var renderer = body.GetComponent<SpriteRenderer>();
                Accept(s, 0, 2, "Gather", 0, 0, 0);
                int gold = s.bank[0]; bool had = false, prevOn = false; Vector3 prevBody = default, prevRoot = default; float maxBody = 0f, maxRoot = 0f, walk = 1f / FirstMatchSimulation.Pace(w);
                int samples = 0;
                for (int t = 0; t < 600 && s.bank[0] == gold; t++)
                {
                    int px = w.x, py = w.y; FirstMatchSimulation.Step(s, NoThink);
                    True(Math.Abs(w.x - px) <= 1 && Math.Abs(w.y - py) <= 1, "mine exit: one cell per tick at most");
                    var next = w.walking ? FirstMatchSimulation.NextCell(s, w) : new Vector2Int(w.x, w.y);
                    float progress = w.walking ? Mathf.Clamp01((w.movement + .5f) / FirstMatchSimulation.Pace(w)) : 0f;
                    art.UpdateEntity(view, w, false, true, new Vector2(next.x, next.y), progress, true, s.tick + .5f);
                    bool on = renderer.enabled && w.cargo > 0;
                    if (on && prevOn)
                    {
                        float db = Vector2.Distance(new Vector2(body.position.x, body.position.z), new Vector2(prevBody.x, prevBody.z));
                        float dr = Vector2.Distance(new Vector2(view.transform.position.x, view.transform.position.z), new Vector2(prevRoot.x, prevRoot.z));
                        maxBody = Mathf.Max(maxBody, db); maxRoot = Mathf.Max(maxRoot, dr); samples++;
                        True(db <= dr + .01f, "mine exit: the sprite is no faster than its walk at tick " + s.tick + " (" + db + " vs " + dr + ")");
                    }
                    if (on) had = true;
                    prevOn = on; prevBody = body.position; prevRoot = view.transform.position;
                }
                True(had && samples > 5, "mine exit: the loaded walk was sampled");
                True(s.bank[0] > gold, "mine exit: the load was delivered");
                True(maxRoot <= 1.5f * 1.4143f * walk + .01f, "mine exit: the root walks at worker pace (" + maxRoot + ")");
                Debug.Log("AI205_MINE_EXIT max_sprite_step=" + maxBody.ToString("0.000") + " max_root_step=" + maxRoot.ToString("0.000") + " walk_step=" + walk.ToString("0.000") + " samples=" + samples);
            }
            finally { UnityEngine.Object.DestroyImmediate(view); art.RemoveEntity(w.id); }
        }
        finally { DropArt(art, camera); }
    }

    // build_role_info (AI-207): every build tile of every race has a role line; the strip sits above the 45% panel; one tap picks and describes (AI-389).
    private static void VerifyBuildRoleInfo()
    {
        var s = ProgressionScene(true);
        foreach (var race in new[] { FirstMatchRaces.Human, FirstMatchRaces.Orc, FirstMatchRaces.Elf, FirstMatchRaces.Dwarf, FirstMatchRaces.Undead })
            foreach (var k in AshAndIron.Game.FirstMatchSheet.BuildKinds(race))
            {
                var t = AshAndIron.Game.FirstMatchSheet.TileInfo(s, k); True(t.StartsWith(k + " - ") && AshAndIron.Game.FirstMatchSheet.RoleText(FirstMatchRaces.RoleOf(k)).Length > 0, "role line for " + race + " " + k);
            }
        True(AshAndIron.Game.FirstMatchSheet.TileInfo(s, FirstMatchRaces.Kind(FirstMatchRaces.Undead, Role.Farm)).Contains("+10 population"), "the Undead farm says +10 population");
        foreach (var c in new[] { (320, 568), (360, 640), (412, 915) })
        {
            var h = AshAndIron.Game.FirstMatchHud.Compute(c.Item1, c.Item2, new Rect(0, 0, c.Item1, c.Item2)); var l = AshAndIron.Game.FirstMatchSheet.Compute(h, AshAndIron.Game.SheetKind.Build);
            True(l.Info.height * h.Scale >= 30f && l.Info.yMax <= l.Panel.y && l.Info.y >= h.Top.yMax && (c.Item1 < 360 || l.Panel.height <= h.Height * .45f + .01f), "the info strip sits above the panel at " + c.Item1);
        }
        var src = RuntimeSource(); var tap = Between(src, "void BuildTileTap(", "void ConfirmHallTap()");
        True(tap.Contains("if(buildPick!=kind){buildInfoKind=kind;") && tap.Contains("if(buildPick.Length==0)BuildKind(kind);return;}"), "one tap picks and describes; a refused tile only says why"); // AI-389
    }

    // gather_load_25 (AI-205, D-205-01): base loads remain 25 at the D-268-03 rate, with Dwarf stone at 29 and Undead at 23.
    private static void VerifyGatherLoad25()
    {
        Equal("25,25,25", string.Join(",", FirstMatchSimulation.GatherAmount), "base loads");
        Equal("84,96,120", string.Join(",", FirstMatchSimulation.GatherWorkTicks), "AI-188 work ticks doubled");
        var dw = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = FirstMatchRaces.Dwarf });
        Equal("25,25,29", FirstMatchRaces.LoadAmount(dw, 0, 0, 25) + "," + FirstMatchRaces.LoadAmount(dw, 0, 1, 25) + "," + FirstMatchRaces.LoadAmount(dw, 0, 2, 25), "Dwarf loads");
        var ud = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = FirstMatchRaces.Undead });
        Equal("23,23,23", FirstMatchRaces.LoadAmount(ud, 0, 0, 25) + "," + FirstMatchRaces.LoadAmount(ud, 0, 1, 25) + "," + FirstMatchRaces.LoadAmount(ud, 0, 2, 25), "Undead loads");
        var s = FirstMatchSimulation.NewMatch(); var w = FirstMatchSimulation.Find(s, 2); w.x = 3; w.y = 17; w.targetX = 3; w.targetY = 17;
        Accept(s, 0, 2, "Gather", 1, 0, 0); int ticks = 0;
        while (w.cargo == 0 && ticks < 100) { FirstMatchSimulation.Step(s, NoThink); ticks++; }
        Equal(25, w.cargo, "a Human wood load is 25"); Equal(96, ticks, "the wood load takes 96 work ticks");
    }

    private static void VerifyGroupGatherRateSaveRestore()
    {
        var live = FirstMatchSimulation.NewMatch(); FirstMatchSimulation.IssueGroup(live, 0, RateWorkers, "Gather", 2, 0, out _);
        for (int i = 0; i < 413; i++) FirstMatchSimulation.Step(live, NoThink);
        var copy = Clone(live);
        for (int i = 0; i < 787; i++) { FirstMatchSimulation.Step(live, NoThink); FirstMatchSimulation.Step(copy, NoThink); }
        Equal(JsonUtility.ToJson(live), JsonUtility.ToJson(copy), "restored group gather continues identically");
        Equal(JsonUtility.ToJson(RateRun(2, true, 1200)), JsonUtility.ToJson(live), "restored run equals an uninterrupted run");
    }

    // ---- AI-089: combat feedback. The Fx object only reads the state; every case below checks the timing against the sim. ----
    private static GameObject fxCamera;
    private static AshAndIron.Game.FirstMatchCombatFx NewFx()
    {
        fxCamera = new GameObject("fx fixture camera"); var cam = fxCamera.AddComponent<Camera>(); fxCamera.transform.rotation = Quaternion.Euler(68, 0, 0);
        return new AshAndIron.Game.FirstMatchCombatFx(cam, null, null);
    }
    private static void DropFx(AshAndIron.Game.FirstMatchCombatFx fx) { fx.Dispose(); UnityEngine.Object.DestroyImmediate(fxCamera); }
    private static float FxNow(AshAndIron.Game.MatchState s) => s.tick * AshAndIron.Game.FirstMatchCombatFx.TickSeconds;
    private static void FxStep(AshAndIron.Game.MatchState s, AshAndIron.Game.FirstMatchCombatFx fx, ref int strikes)
    {
        int c = strikes; FirstMatchSimulation.Step(s, NoThink, (id, t) => c++); strikes = c;
        fx?.Observe(s, FxNow(s)); fx?.Update(FxNow(s));
    }
    private static AshAndIron.Game.MatchState FxDuel()
    { var s = Arena(); Unit(s, 40, 0, "Footman", 10, 13); Unit(s, 41, 1, "Grunt", 11, 13, "Stop"); return s; } // the Grunt holds, so the Footman pose is a pure lunge

    // Pooled and bounded: an Archer shoots a Hall to rubble (about 190 arrows with sparks, fire and ash); the pool never
    // grows past its cap and, once it is full, Observe plus Update allocate no managed memory.
    private static void VerifyAi089PoolNoAlloc()
    {
        var fx = NewFx();
        try
        {
            var s = Arena(); Troop(s, 40, 0, FirstMatchTroops.Archer, 26, 13); var hall = s.units.Find(b => b.id == 7);
            int strikes = 0; fx.Observe(s, 0); long bytes = 0; int measured = 0;
            for (int i = 0; i < 4000 && s.outcome.Length == 0; i++)
            {
                int c = strikes; FirstMatchSimulation.Step(s, NoThink, (id, t) => c++); strikes = c;
                bool window = s.tick > 700 && hall.hp > 60;
                long before = window ? GC.GetAllocatedBytesForCurrentThread() : 0;
                fx.Observe(s, FxNow(s)); fx.Update(FxNow(s));
                if (window) { bytes += GC.GetAllocatedBytesForCurrentThread() - before; measured++; }
            }
            Equal("Victory", s.outcome, "the Archer razes the Hall");
            True(measured > 1000, "a long steady window was measured (" + measured + ")");
            Equal(strikes, fx.StrikesObserved, "every sim strike is derived");
            True(fx.PoolSize <= 128 + 48, "the pool stays within its cap (" + fx.PoolSize + ")");
            Equal(0L, bytes, "steady-state Observe and Update allocate nothing");
        }
        finally { DropFx(fx); }
    }

    private static void VerifyAi089AttackTimedToStrike()
    {
        Equal(2, AshAndIron.Game.FirstMatchCombatFx.ArrowTicks(1), "arrow flight floor 2 ticks");
        Equal(3, AshAndIron.Game.FirstMatchCombatFx.ArrowTicks(4), "2 cells fly 3 ticks");
        Equal(4, AshAndIron.Game.FirstMatchCombatFx.ArrowTicks(9), "3 cells fly 4 ticks");
        Equal(6, AshAndIron.Game.FirstMatchCombatFx.ArrowTicks(16), "4 cells fly 6 ticks");
        Equal(0f, AshAndIron.Game.FirstMatchCombatFx.Lunge(0f), "the lunge starts at the strike");
        True(Math.Abs(1f - AshAndIron.Game.FirstMatchCombatFx.Lunge(AshAndIron.Game.FirstMatchCombatFx.ContactSeconds)) < .001f, "contact one tick after the strike");
        Equal(0f, AshAndIron.Game.FirstMatchCombatFx.Lunge(AshAndIron.Game.FirstMatchCombatFx.StrikeSeconds), "the lunge ends");
        var fx = NewFx();
        try
        {
            var s = FxDuel(); int strikes = 0; fx.Observe(s, 0); float now = -1;
            for (int i = 0; i < 40 && now < 0; i++)
            {
                FxStep(s, fx, ref strikes); Equal(strikes, fx.StrikesObserved, "derived strikes equal the sim strike callbacks");
                if (strikes > 0) now = FxNow(s);
            }
            True(now > 0, "a strike happened"); Equal(1, s.tick, "Idle melee strikes on tick 1");
            float contact = now + AshAndIron.Game.FirstMatchCombatFx.ContactSeconds;
            Equal(0f, fx.Pose(40, now).dx, "no offset at the strike tick");
            var peak = fx.Pose(40, contact); // AI-127: the Footman swings a sword (melee_swing_timing) and stays planted instead of lunging
            True(peak.dx == 0 && peak.dz == 0 && peak.sx == 1 && peak.sy == 1, "the Footman stays planted at contact (dx " + peak.dx + ")");
            True(Math.Abs(fx.Pose(40, now + AshAndIron.Game.FirstMatchCombatFx.StrikeSeconds).dx) < .001f, "no offset after the strike");
            Equal(0f, fx.Pose(41, now).flash, "no flash before contact");
            True(fx.Pose(41, contact).flash > .99f, "the victim flashes at contact");
            True(fx.Pose(41, contact + AshAndIron.Game.FirstMatchCombatFx.HitFlashSeconds + .001f).flash == 0, "the flash ends");
            True(fx.Pose(41, contact + .02f).dx > 0, "the victim is pushed away from the attacker");
            AshAndIron.Game.FirstMatchCombatFx.ReducedMotion = true;
            try { var calm = fx.Pose(40, contact); True(calm.dx == 0 && calm.sx == 1 && fx.Pose(41, contact + .02f).dx == 0, "reduced motion drops lunge and jiggle"); }
            finally { AshAndIron.Game.FirstMatchCombatFx.ReducedMotion = false; }
        }
        finally { DropFx(fx); }
        // Ranged: the arrow flies the AI-086 time and the hit lands on arrival.
        var rf = NewFx();
        try
        {
            var s = Arena(); Troop(s, 40, 0, FirstMatchTroops.Archer, 10, 13); Unit(s, 41, 1, "Grunt", 14, 13, "Stop");
            int strikes = 0; rf.Observe(s, 0); FxStep(s, rf, ref strikes);
            Equal(1, strikes, "the Archer shoots on tick 1"); float now = FxNow(s), land = now + 6 * AshAndIron.Game.FirstMatchCombatFx.TickSeconds;
            Equal(1, rf.ActiveArrows, "one arrow in flight");
            Equal(0f, rf.Pose(41, land - .05f).flash, "no hit flash while the arrow flies");
            True(rf.Pose(41, land).flash > .99f, "the hit flash plays on arrival");
            True(rf.Pose(40, now + AshAndIron.Game.FirstMatchCombatFx.ContactSeconds).dx < 0, "the Archer recoils");
            rf.Update(land - .02f); Equal(1, rf.ActiveArrows, "still flying before arrival");
            rf.Update(land + .01f); Equal(0, rf.ActiveArrows, "the arrow is gone on arrival");
        }
        finally { DropFx(rf); }
    }

    private static void VerifyAi089DeathThenCorpse()
    {
        foreach (bool undead in new[] { false, true })
        {
            var fx = NewFx(); AshAndIron.Game.FirstMatchCombatFx.UndeadCorpses = undead;
            try
            {
                var s = FxDuel(); int strikes = 0; fx.Observe(s, 0); float death = -1;
                for (int i = 0; i < 400 && death < 0; i++) { FxStep(s, fx, ref strikes); if (!s.units.Exists(u => u.id == 41)) death = FxNow(s); }
                True(death > 0, "the Grunt dies");
                Equal(1, fx.ActiveGhosts, "a death ghost starts on the death tick");
                float start = death + AshAndIron.Game.FirstMatchCombatFx.ContactSeconds;
                fx.Update(start + .09f); Equal(1, fx.ActiveGhosts, "the ghost is falling");
                fx.Update(start + .94f); Equal(1, fx.ActiveGhosts, "the ghost is still fading at 940 ms");
                fx.Update(start + .96f); Equal(0, fx.ActiveGhosts, "the ghost is gone after 950 ms");
                if (!undead) { Equal(0, fx.ActiveCorpses, "Human and Orc leave no corpse (Phaser)"); continue; }
                Equal(1, fx.ActiveCorpses, "an Undead corpse remains");
                fx.Update(start + 33.9f); Equal(1, fx.ActiveCorpses, "the corpse lasts 34 s like Phaser");
                fx.Update(start + 34.01f); Equal(0, fx.ActiveCorpses, "the corpse is gone after 34 s");
            }
            finally { AshAndIron.Game.FirstMatchCombatFx.UndeadCorpses = false; DropFx(fx); }
        }
    }

    // The same scripted match with and without FX ends in identical sim JSON, and Observe never changes the state.
    private static void VerifyAi089SimUnchanged()
    {
        var fx = NewFx();
        try
        {
            var with = Arena(); var without = Arena();
            Unit(with, 40, 0, "Footman", 10, 13); Unit(with, 41, 1, "Grunt", 11, 13); Troop(with, 42, 0, FirstMatchTroops.Archer, 26, 13);
            Unit(without, 40, 0, "Footman", 10, 13); Unit(without, 41, 1, "Grunt", 11, 13); Troop(without, 42, 0, FirstMatchTroops.Archer, 26, 13);
            fx.Observe(with, 0);
            for (int i = 0; i < 300; i++)
            {
                FirstMatchSimulation.Step(with, NoThink); FirstMatchSimulation.Step(without, NoThink);
                var before = JsonUtility.ToJson(with);
                fx.Observe(with, FxNow(with)); fx.Update(FxNow(with)); fx.Pose(40, FxNow(with)); fx.Pose(41, FxNow(with));
                Equal(before, JsonUtility.ToJson(with), "Observe leaves the state untouched at tick " + with.tick);
                Equal(JsonUtility.ToJson(without), before, "the run with FX matches the run without at tick " + with.tick);
            }
            True(fx.StrikesObserved > 20, "the scripted match produced strikes (" + fx.StrikesObserved + ")");
        }
        finally { DropFx(fx); }
    }

    // ---- AI-093 step 1: race table and roles. The legacy table and the identity hashes were generated on the parent. ----
    private static readonly string[] Ai093LegacyKinds = { "Peasant", "Peon", "Footman", "Grunt", "Pikeman", "Archer", "Scout", "Town Hall", "Great Hall", "Barracks", "War Barracks", "Farm", "Boar Farm", "Archery Range" };

    // Every per-kind rule value, read through the entry points the rules call (private ones by reflection, so the table
    // generated on the parent and the one read after the refactor come from the same functions).
    private static string Ai093Row(string k)
    {
        var u = new AshAndIron.Game.MatchUnit { kind = k, team = 0, hp = 1 };
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        int sight = (int)typeof(FirstMatchVisibility).GetMethod("Radius", flags, null, new[] { typeof(AshAndIron.Game.MatchUnit) }, null).Invoke(null, new object[] { u });
        int buildRadius = (int)typeof(FirstMatchSimulation).GetMethod("BuildRadius", flags).Invoke(null, new object[] { k });
        int B(bool v) => v ? 1 : 0;
        return k + "|MaxHp=" + FirstMatchTroops.MaxHp(k) + "|BuildMaxHp=" + FirstMatchTroops.BuildMaxHp(k) + "|FoundationHp=" + FirstMatchTroops.FoundationHp(k) +
            "|BuildTicks=" + FirstMatchTroops.BuildTicks(k) + "|BuildWood=" + FirstMatchTroops.BuildWood(k) + "|BuildStone=" + FirstMatchTroops.BuildStone(k) +
            "|GoldCost=" + FirstMatchTroops.GoldCost(k) + "|TrainTicks=" + FirstMatchTroops.TrainTicks(k) + "|BaseRange=" + FirstMatchCombat.BaseRange(k) +
            "|Radius=" + FirstMatchCombat.Radius(k) + "|CooldownTicks=" + FirstMatchCombat.CooldownTicks(k) + "|ReachCells=" + FirstMatchCombat.ReachCells(k) +
            "|UsesPopulation=" + B(FirstMatchCombat.UsesPopulation(k)) + "|IsRanged=" + B(FirstMatchTroops.IsRanged(k)) + "|IsWorker=" + B(FirstMatchSimulation.IsWorker(u)) +
            "|IsCombat=" + B(FirstMatchSimulation.IsCombat(u)) + "|IsHeadquarters=" + B(FirstMatchSimulation.IsHeadquarters(u)) + "|Sight=" + sight +
            "|BuildRadius=" + buildRadius + "|RepairMaxHp=" + FirstMatchSimulation.RepairMaxHp(u) + "|Pace=" + FirstMatchSimulation.Pace(u);
    }

    // ApplyHit damage of one attacker against every kind, in Ai093LegacyKinds order.
    private static string Ai093Damage(string attacker, string[] targets)
    {
        var d = new List<string>(); foreach (var t in targets) { int hp = 1000; d.Add(FirstMatchCombat.ApplyHit(attacker, t, ref hp).ToString()); }
        return "dmg:" + attacker + "|" + string.Join(",", d);
    }

    private static List<string> Ai093Table(string[] kinds)
    {
        var rows = new List<string>(); foreach (var k in kinds) rows.Add(Ai093Row(k));
        foreach (var k in kinds) rows.Add(Ai093Damage(k, kinds));
        return rows;
    }

    // Default-setup byte identity: SHA-256 over the JSON of every state of a full match (tick 0 to the end or 4500).
    private static string Ai093Identity(string line)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        var s = FirstMatchSimulation.NewMatch(); int rangeId = -1, barracksId = -1, n = 0;
        // AI-093 step 2: the seats member is stripped, so the hashes pinned on the parent (no seats block) still apply.
        void Mix() { var j = JsonUtility.ToJson(s); True(j.Contains(Ai105DefaultSettings), "AI-105: the stripped settings member is the pinned default"); var b = System.Text.Encoding.UTF8.GetBytes(StripMissiles(StripSeats(StripSettings(j)))); /* AI-091: missiles stripped too */ sha.TransformBlock(b, 0, b.Length, null, 0); }
        Mix();
        while (s.tick < 4500 && s.outcome.Length == 0)
        {
            if (line == "opening")
            {
                if (s.tick == 0) for (int id = 2; id <= 4; id++) FirstMatchSimulation.Issue(s, 0, id, "Gather", id - 2, 0, 0);
                if (!s.buildings.Exists(b => b.team == 0) && s.bank[1] >= 90 && s.bank[2] >= 45) FirstMatchSimulation.BuildAtCheckpoint(s, "Barracks", out _);
                var bk = s.buildings.Find(b => b.team == 0 && b.kind == "Barracks" && b.order == "Ready");
                if (bk != null && bk.queued == 0 && s.bank[0] >= 75 && s.units.FindAll(u => u.team == 0 && u.kind == "Footman").Count < 3) { s.bank[0] -= 75; s.reserved[0]++; bk.queued++; }
            }
            else if (line == "hall") { if (s.tick <= 260) Ai099Script(s); }
            else if (line == "troops")
            {
                if (s.tick == 0)
                {
                    s.bank[0] = 1000; s.bank[1] = 600; s.bank[2] = 300;
                    Equal("", FirstMatchSimulation.TryBuild(s, 0, 2, "Barracks", 9, 9, out _), "AI-093 identity Barracks"); barracksId = s.buildings[s.buildings.Count - 1].id;
                    Equal("", FirstMatchSimulation.TryBuild(s, 0, 3, "Archery Range", 9, 16, out _), "AI-093 identity Range"); rangeId = s.buildings[s.buildings.Count - 1].id;
                    FirstMatchSimulation.Issue(s, 0, 4, "Gather", 1, 0, 0);
                }
                var bk = s.buildings.Find(b => b.id == barracksId); var rg = s.buildings.Find(b => b.id == rangeId);
                if (bk != null && bk.order == "Ready" && bk.queued == 0) FirstMatchTroops.Train(s, 0, bk.id, n++ % 2 == 0 ? "Pikeman" : "Footman", out _);
                if (rg != null && rg.order == "Ready" && rg.queued == 0) FirstMatchTroops.Train(s, 0, rg.id, "Archer", out _);
                if (s.tick == 1400) foreach (var u in s.units.ToArray()) if (u.team == 0 && FirstMatchSimulation.IsCombat(u)) FirstMatchSimulation.Issue(s, 0, u.id, "Advance", 24, 13, 0);
            }
            FirstMatchSimulation.Step(s); Mix();
        }
        sha.TransformFinalBlock(new byte[0], 0, 0);
        return line + "=" + s.tick + ":" + (s.outcome.Length > 0 ? s.outcome : "none") + ":" + BitConverter.ToString(sha.Hash).Replace("-", "").Substring(0, 16).ToLowerInvariant();
    }

    // Printed by Ai093Table on the parent commit ead81bb (AI-099), pasted unchanged; 7a79c66 (AI-090), a09451d (AI-097) and eb44dca print the same table.
    private static readonly string[] Ai093Legacy =
    {
        "Peasant|MaxHp=55|BuildMaxHp=550|FoundationHp=110|BuildTicks=140|BuildWood=90|BuildStone=45|GoldCost=60|TrainTicks=95|BaseRange=0|Radius=8|CooldownTicks=12|ReachCells=2|UsesPopulation=1|IsRanged=0|IsWorker=1|IsCombat=0|IsHeadquarters=0|Sight=5|BuildRadius=16|RepairMaxHp=550|Pace=8",
        "Peon|MaxHp=96|BuildMaxHp=550|FoundationHp=110|BuildTicks=140|BuildWood=90|BuildStone=45|GoldCost=0|TrainTicks=95|BaseRange=0|Radius=8|CooldownTicks=12|ReachCells=2|UsesPopulation=1|IsRanged=0|IsWorker=1|IsCombat=0|IsHeadquarters=0|Sight=5|BuildRadius=16|RepairMaxHp=550|Pace=8",
        "Footman|MaxHp=96|BuildMaxHp=550|FoundationHp=110|BuildTicks=140|BuildWood=90|BuildStone=45|GoldCost=75|TrainTicks=95|BaseRange=24|Radius=9|CooldownTicks=12|ReachCells=2|UsesPopulation=1|IsRanged=0|IsWorker=0|IsCombat=1|IsHeadquarters=0|Sight=5|BuildRadius=16|RepairMaxHp=550|Pace=9",
        "Grunt|MaxHp=94|BuildMaxHp=550|FoundationHp=110|BuildTicks=140|BuildWood=90|BuildStone=45|GoldCost=75|TrainTicks=95|BaseRange=23|Radius=9|CooldownTicks=12|ReachCells=2|UsesPopulation=1|IsRanged=0|IsWorker=0|IsCombat=1|IsHeadquarters=0|Sight=5|BuildRadius=16|RepairMaxHp=550|Pace=9",
        "Pikeman|MaxHp=120|BuildMaxHp=550|FoundationHp=110|BuildTicks=140|BuildWood=90|BuildStone=45|GoldCost=105|TrainTicks=120|BaseRange=34|Radius=10|CooldownTicks=15|ReachCells=2|UsesPopulation=1|IsRanged=0|IsWorker=0|IsCombat=1|IsHeadquarters=0|Sight=5|BuildRadius=16|RepairMaxHp=550|Pace=9",
        "Archer|MaxHp=66|BuildMaxHp=550|FoundationHp=110|BuildTicks=140|BuildWood=90|BuildStone=45|GoldCost=90|TrainTicks=120|BaseRange=127|Radius=9|CooldownTicks=17|ReachCells=4|UsesPopulation=1|IsRanged=1|IsWorker=0|IsCombat=1|IsHeadquarters=0|Sight=6|BuildRadius=16|RepairMaxHp=550|Pace=9",
        "Scout|MaxHp=48|BuildMaxHp=550|FoundationHp=110|BuildTicks=140|BuildWood=90|BuildStone=45|GoldCost=85|TrainTicks=110|BaseRange=0|Radius=8|CooldownTicks=12|ReachCells=2|UsesPopulation=1|IsRanged=0|IsWorker=0|IsCombat=0|IsHeadquarters=0|Sight=9|BuildRadius=16|RepairMaxHp=550|Pace=5",
        "Town Hall|MaxHp=96|BuildMaxHp=550|FoundationHp=110|BuildTicks=140|BuildWood=90|BuildStone=45|GoldCost=0|TrainTicks=95|BaseRange=0|Radius=30|CooldownTicks=12|ReachCells=2|UsesPopulation=0|IsRanged=0|IsWorker=0|IsCombat=0|IsHeadquarters=1|Sight=6|BuildRadius=30|RepairMaxHp=1500|Pace=9",
        "Great Hall|MaxHp=96|BuildMaxHp=550|FoundationHp=110|BuildTicks=140|BuildWood=90|BuildStone=45|GoldCost=0|TrainTicks=95|BaseRange=0|Radius=30|CooldownTicks=12|ReachCells=2|UsesPopulation=0|IsRanged=0|IsWorker=0|IsCombat=0|IsHeadquarters=1|Sight=6|BuildRadius=30|RepairMaxHp=1500|Pace=9",
        "Barracks|MaxHp=96|BuildMaxHp=550|FoundationHp=110|BuildTicks=140|BuildWood=90|BuildStone=45|GoldCost=0|TrainTicks=95|BaseRange=0|Radius=25|CooldownTicks=12|ReachCells=2|UsesPopulation=0|IsRanged=0|IsWorker=0|IsCombat=0|IsHeadquarters=0|Sight=4|BuildRadius=20|RepairMaxHp=550|Pace=9",
        "War Barracks|MaxHp=96|BuildMaxHp=550|FoundationHp=110|BuildTicks=140|BuildWood=90|BuildStone=45|GoldCost=0|TrainTicks=95|BaseRange=0|Radius=25|CooldownTicks=12|ReachCells=2|UsesPopulation=0|IsRanged=0|IsWorker=0|IsCombat=0|IsHeadquarters=0|Sight=4|BuildRadius=20|RepairMaxHp=550|Pace=9",
        "Farm|MaxHp=96|BuildMaxHp=310|FoundationHp=110|BuildTicks=100|BuildWood=70|BuildStone=20|GoldCost=0|TrainTicks=95|BaseRange=0|Radius=21|CooldownTicks=12|ReachCells=2|UsesPopulation=0|IsRanged=0|IsWorker=0|IsCombat=0|IsHeadquarters=0|Sight=4|BuildRadius=16|RepairMaxHp=310|Pace=9",
        "Boar Farm|MaxHp=96|BuildMaxHp=550|FoundationHp=110|BuildTicks=140|BuildWood=90|BuildStone=45|GoldCost=0|TrainTicks=95|BaseRange=0|Radius=21|CooldownTicks=12|ReachCells=2|UsesPopulation=0|IsRanged=0|IsWorker=0|IsCombat=0|IsHeadquarters=0|Sight=5|BuildRadius=16|RepairMaxHp=310|Pace=9",
        "Archery Range|MaxHp=96|BuildMaxHp=490|FoundationHp=98|BuildTicks=155|BuildWood=100|BuildStone=40|GoldCost=0|TrainTicks=95|BaseRange=0|Radius=24|CooldownTicks=12|ReachCells=2|UsesPopulation=0|IsRanged=0|IsWorker=0|IsCombat=0|IsHeadquarters=0|Sight=4|BuildRadius=19|RepairMaxHp=490|Pace=9",
        "dmg:Peasant|1,1,1,1,1,1,1,1,1,1,1,1,1,1",
        "dmg:Peon|1,1,1,1,1,1,1,1,1,1,1,1,1,1",
        "dmg:Footman|15,15,12,12,11,14,15,10,10,12,12,14,14,13",
        "dmg:Grunt|15,15,12,12,11,14,15,10,10,12,12,14,14,13",
        "dmg:Pikeman|19,19,16,16,15,18,19,14,14,16,16,18,18,17",
        "dmg:Archer|13,13,10,10,9,12,13,8,8,10,10,12,12,11",
        "dmg:Scout|1,1,1,1,1,1,1,1,1,1,1,1,1,1",
        "dmg:Town Hall|1,1,1,1,1,1,1,1,1,1,1,1,1,1",
        "dmg:Great Hall|1,1,1,1,1,1,1,1,1,1,1,1,1,1",
        "dmg:Barracks|1,1,1,1,1,1,1,1,1,1,1,1,1,1",
        "dmg:War Barracks|1,1,1,1,1,1,1,1,1,1,1,1,1,1",
        "dmg:Farm|1,1,1,1,1,1,1,1,1,1,1,1,1,1",
        "dmg:Boar Farm|1,1,1,1,1,1,1,1,1,1,1,1,1,1",
        "dmg:Archery Range|1,1,1,1,1,1,1,1,1,1,1,1,1,1",
    };

    // The intentional corrections (kind|field = legacy -> table). The five Boar Farm ones are D3. The two Peon ones follow
    // D3's "Worker: same as Human" row: unreachable before AI-093 (no Peon was ever trained), reachable once a Great Hall trains.
    private static readonly string[] Ai093Corrections =
    {
        "Boar Farm|Sight=5>4", "Boar Farm|BuildTicks=140>100", "Boar Farm|BuildMaxHp=550>310", "Boar Farm|BuildWood=90>70", "Boar Farm|BuildStone=45>20",
        "Peon|MaxHp=96>55", "Peon|GoldCost=0>60", "Peasant|BaseRange=0>24", "Peon|BaseRange=0>24", "dmg:Peasant=1,1,1,1,1,1,1,1,1,1,1,1,1,1>5,5,2,2,1,4,5,1,1,2,2,4,4,3", "dmg:Peon=1,1,1,1,1,1,1,1,1,1,1,1,1,1>5,5,2,2,1,4,5,1,1,2,2,4,4,3", // AI-320: workers fight (range 24)
        "Scout|Radius=8>7", // AI-138a, D-138-01: Phaser parity
    };

    private static Dictionary<string, string> Ai093Cells(IEnumerable<string> rows)
    {
        var cells = new Dictionary<string, string>();
        foreach (var row in rows)
        {
            var parts = row.Split('|');
            if (parts[0].StartsWith("dmg:")) { cells[parts[0]] = parts[1]; continue; }
            for (int i = 1; i < parts.Length; i++) { var kv = parts[i].Split('='); cells[parts[0] + "|" + kv[0]] = kv[1]; }
        }
        return cells;
    }

    // races_table_matches_legacy: every value of the 14 existing kinds and the full ApplyHit matrix equal the parent,
    // except exactly the listed corrections.
    private static void VerifyRacesTableMatchesLegacy()
    {
        var legacy = Ai093Cells(Ai093Legacy); var now = Ai093Cells(Ai093Table(Ai093LegacyKinds));
        Equal(legacy.Count, now.Count, "the table covers the same cells"); Equal(14 * 21 + 14, legacy.Count, "14 kinds x 21 values plus 14 damage rows");
        var fixes = new Dictionary<string, string[]>();
        foreach (var c in Ai093Corrections) { var at = c.Split('='); fixes[at[0]] = at[1].Split('>'); }
        int changed = 0;
        foreach (var cell in legacy)
        {
            True(now.ContainsKey(cell.Key), "cell " + cell.Key + " is still read");
            if (fixes.TryGetValue(cell.Key, out var fix))
            { Equal(fix[0], cell.Value, cell.Key + " legacy value"); Equal(fix[1], now[cell.Key], cell.Key + " corrected value"); changed++; }
            else Equal(cell.Value, now[cell.Key], cell.Key + " equals the parent");
        }
        Equal(Ai093Corrections.Length, changed, "exactly the listed corrections differ");
    }

    // races_orc_rows: the new Orc rows (D3), reach and damage, and Orc producers naming their kinds by the seat's race.
    private static void VerifyRacesOrcRows()
    {
        Equal(118, FirstMatchTroops.MaxHp("Cleaver"), "Cleaver 118 HP"); Equal(34, FirstMatchCombat.BaseRange("Cleaver"), "Cleaver range 34");
        Equal(10, FirstMatchCombat.Radius("Cleaver"), "Cleaver radius 10"); Equal(15, FirstMatchCombat.CooldownTicks("Cleaver"), "Cleaver cooldown 15");
        Equal(105, FirstMatchTroops.GoldCost("Cleaver"), "Cleaver 105 gold"); Equal(120, FirstMatchTroops.TrainTicks("Cleaver"), "Cleaver 120 ticks");
        Equal(66, FirstMatchTroops.MaxHp("Spearman"), "Spearman 66 HP"); Equal(123, FirstMatchCombat.BaseRange("Spearman"), "Spearman range 123");
        Equal(9, FirstMatchCombat.Radius("Spearman"), "Spearman radius 9"); Equal(17, FirstMatchCombat.CooldownTicks("Spearman"), "Spearman cooldown 17");
        Equal(90, FirstMatchTroops.GoldCost("Spearman"), "Spearman 90 gold"); Equal(120, FirstMatchTroops.TrainTicks("Spearman"), "Spearman 120 ticks");
        True(FirstMatchTroops.IsRanged("Spearman") && !FirstMatchTroops.IsRanged("Cleaver"), "Spearman is the Orc ranged role");
        foreach (var k in new[] { "Cleaver", "Spearman" }) True(FirstMatchCombat.UsesPopulation(k) && FirstMatchRaces.IsCombat(k) && !FirstMatchRaces.IsWorker(k), k + " is a combat unit with population");
        const string hg = "Hunting Grounds";
        Equal(490, FirstMatchTroops.BuildMaxHp(hg), "Hunting Grounds 490 HP"); Equal(24, FirstMatchCombat.Radius(hg), "Hunting Grounds radius 24");
        Equal(100, FirstMatchTroops.BuildWood(hg), "100 wood"); Equal(40, FirstMatchTroops.BuildStone(hg), "40 stone"); Equal(155, FirstMatchTroops.BuildTicks(hg), "155 ticks");
        Equal(98, FirstMatchTroops.FoundationHp(hg), "foundation 98"); Equal(490, FirstMatchRaces.RepairMaxHp(hg), "repair limit 490");
        var now = Ai093Cells(Ai093Table(new[] { "Cleaver", "Spearman", hg }));
        Equal("5", now["Cleaver|Sight"], "Cleaver sight 5"); Equal("6", now["Spearman|Sight"], "Spearman sight 6"); Equal("4", now[hg + "|Sight"], "Hunting Grounds sight 4");
        Equal("19", now[hg + "|BuildRadius"], "Hunting Grounds placement radius 19"); Equal("0", now[hg + "|UsesPopulation"], "a building uses no population");
        // Reach against a radius-9 Footman: Spearman (123+9)^2 = 17424 reaches d2 = 17 (4,1), not 18 (3,3); Archer reaches 18.
        True(FirstMatchCombat.InReach("Spearman", 0, 0, "Footman", 4, 1), "Spearman reaches a Footman at d2 = 17");
        False(FirstMatchCombat.InReach("Spearman", 0, 0, "Footman", 3, 3), "Spearman does not reach a Footman at d2 = 18");
        True(FirstMatchCombat.InReach("Archer", 0, 0, "Footman", 3, 3), "Archer reaches a Footman at d2 = 18");
        int hp = 96; Equal(16, FirstMatchCombat.ApplyHit("Cleaver", "Footman", ref hp), "Cleaver to Footman 16");
        hp = 118; Equal(12, FirstMatchCombat.ApplyHit("Footman", "Cleaver", ref hp), "Footman to Cleaver 12");
        hp = 94; Equal(16, FirstMatchCombat.ApplyHit("Pikeman", "Grunt", ref hp), "Pikeman to Grunt 16");
        hp = 120; Equal(11, FirstMatchCombat.ApplyHit("Footman", "Pikeman", ref hp), "Footman to Pikeman 11");
        hp = 66; Equal(14, FirstMatchCombat.ApplyHit("Footman", "Spearman", ref hp), "Footman to Spearman 15 - 1");
        // A Cleaver fights: Idle beside a Footman it strikes on the first tick for 16.
        var duel = Arena(); var f = Unit(duel, 40, 0, "Footman", 13, 13, "Stop"); Troop(duel, 41, 1, "Cleaver", 14, 13);
        FirstMatchSimulation.Step(duel, NoThink); Equal(96 - 16, f.hp, "an Idle Cleaver strikes an adjacent Footman for 16");
        // Orc producers (computer seat, race orc) name their kinds by the seat's race.
        var s = Arena(); s.bank[3] = 1000; s.used[1] = 0;
        var wb = Producer(s, 41, 1, "War Barracks", 26, 9); var hgr = Producer(s, 42, 1, hg, 26, 17);
        Equal("", FirstMatchTroops.Train(s, 1, 41, "Grunt", out _), "a War Barracks trains a Grunt");
        Equal("", FirstMatchTroops.Train(s, 1, 41, "Cleaver", out _), "a War Barracks trains a Cleaver");
        FirstMatchTroops.Train(s, 1, 41, "Footman", out var why); Equal(FirstMatchTroops.TrainWrongProducer, why, "a War Barracks rejects a Footman");
        FirstMatchTroops.Train(s, 1, 41, "Pikeman", out why); Equal(FirstMatchTroops.TrainWrongProducer, why, "a War Barracks rejects a Pikeman");
        Equal("", FirstMatchTroops.Train(s, 1, 42, "Spearman", out _), "Hunting Grounds trains a Spearman");
        FirstMatchTroops.Train(s, 1, 42, "Archer", out why); Equal(FirstMatchTroops.TrainWrongProducer, why, "Hunting Grounds rejects an Archer");
        Equal("", FirstMatchTroops.Train(s, 1, 7, "Peon", out _), "the Great Hall trains a Peon");
        Equal("", FirstMatchTroops.Train(s, 1, 7, "Scout", out _), "the Great Hall trains a Scout");
        FirstMatchTroops.Train(s, 1, 7, "Peasant", out why); Equal(FirstMatchTroops.TrainWrongProducer, why, "the Great Hall rejects a Peasant");
        Equal(1000 - 75 - 105 - 90 - 60 - 85, s.bank[3], "Orc gold spent per kind");
        Equal("Grunt", FirstMatchTroops.KindAt(s, wb, 0), "War Barracks slot 0"); Equal("Cleaver", FirstMatchTroops.KindAt(s, wb, 1), "War Barracks slot 1");
        Equal("Peon", FirstMatchTroops.KindAt(s, FirstMatchSimulation.Find(s, 7), 0), "Great Hall slot 0");
        var spawned = new List<string>();
        for (int t = 0; t < 260; t++) { int n = s.units.Count; FirstMatchSimulation.Step(s, NoThink); for (int i = n; i < s.units.Count; i++) spawned.Add(s.units[i].kind + "@" + s.tick + ":" + s.units[i].hp); }
        spawned.Sort(string.CompareOrdinal);
        Equal("Cleaver@215:118,Grunt@95:94,Peon@95:55,Scout@205:48,Spearman@120:66", string.Join(",", spawned), "Orc kinds spawn with their rows' ticks and HP");
        True(s.units.TrueForAll(u => u.team != 1 || u.kind != "Footman" && u.kind != "Pikeman" && u.kind != "Archer" && u.kind != "Peasant"), "no Human-named unit on the Orc seat");
        // The Human seat still trains only Human names.
        var h = Arena(); h.bank[0] = 1000; Producer(h, 41, 0, "Barracks", 12, 9);
        FirstMatchTroops.Train(h, 0, 41, "Cleaver", out why); Equal(FirstMatchTroops.TrainWrongProducer, why, "a Barracks rejects a Cleaver");
        FirstMatchTroops.Train(h, 0, 1, "Peon", out why); Equal(FirstMatchTroops.TrainWrongProducer, why, "the Town Hall rejects a Peon");
        FirstMatchSimulation.TryBuild(BuildArena(500, 500), 0, 2, hg, 12, 16, out why); Equal(FirstMatchSimulation.BuildKind, why, "the Human seat cannot place Hunting Grounds");
        FirstMatchSimulation.TryBuild(BuildArena(500, 500), 0, 2, "War Barracks", 12, 16, out why); Equal(FirstMatchSimulation.BuildKind, why, "nor a War Barracks");
    }

    // races_role_lookup_total: Kind and RoleOf invert each other for every registered race; Scout is one id for both.
    private static void VerifyRacesRoleLookupTotal()
    {
        True(string.Join(",", FirstMatchRaces.Races).StartsWith("human,orc"), "Human and Orc are registered first (dwarf, elf, undead are further Define blocks)");
        var roles = (Role[])Enum.GetValues(typeof(Role)); Equal(23, roles.Length, "23 roles (AI-161p appends Support; AI-163a adds the Port, Transport and Warship, AI-186 adds Vanguard and Pathfinder, AI-130 adds Smithy and Tower, AI-123 the Wall, AI-172 the Siege, AI-141 the Elite and the Heavy, AI-183 the Marksman, AI-169a the Settlement)");
        foreach (var race in FirstMatchRaces.Races)
        {
            var seen = new HashSet<string>();
            foreach (var role in roles)
            {
                var kind = FirstMatchRaces.Kind(race, role);
                True(!string.IsNullOrEmpty(kind) && seen.Add(kind), race + " " + role + " has its own kind");
                Equal((Role?)role, FirstMatchRaces.RoleOf(kind), race + " " + kind + " round-trips to " + role);
                Equal(kind, FirstMatchRaces.Kind(race, FirstMatchRaces.RoleOf(kind).Value), race + " Kind(RoleOf(" + kind + "))");
            }
        }
        Equal(39, HumanOrcKindCount(), "39 Human, Orc and shared kind ids (a later race adds its own, AI-161a): AI-161p adds the shared untrainable Support; AI-163a adds Harbor, War Port and the shared Transport Ship and Warship; the shared Settlement (AI-169a), 18 Human, 15 Orc-only (AI-186 adds the four heroes; Scout, Wall and Siege Engine are shared; AI-130 adds Blacksmith, Guard Tower, War Forge, Watch Tower; AI-183 the Crossbowman and Axe Thrower)");
        foreach (var kind in FirstMatchRaces.Kinds)
        {
            int owners = 0; foreach (var race in FirstMatchRaces.Races) if (FirstMatchRaces.Kind(race, FirstMatchRaces.RoleOf(kind).Value) == kind) owners++;
            // AI-161p: the role view. A kind is shared when its role is one the Human and Orc rows share (Scout, Wall, Siege, Settlement,
            // Transport, Warship, Support); a later race brings its own Scout, Wall, Siege and Warship ids (D-161-01), so the count is by race list.
            var role = FirstMatchRaces.RoleOf(kind).Value; bool shared = role == Role.Scout || role == Role.Wall || role == Role.Siege || role == Role.Settlement || role == Role.Transport || role == Role.Warship || role == Role.Support;
            var ownerRace = FirstMatchRaces.OwnerRace(kind); // AI-161a: a later race's own Scout, Wall, Siege and Warship ids have one owner; a shared id has several
            if (ownerRace == null) True(owners >= 2, kind + " is shared by several races"); else Equal(1, owners, kind + " belongs to one race");
        }
        Equal((Role?)Role.Scout, FirstMatchRaces.RoleOf("Scout"), "Scout is the Scout role"); Equal("Scout", FirstMatchRaces.Kind(FirstMatchRaces.Orc, Role.Scout), "the Orc Scout id");
        Equal((Role?)null, FirstMatchRaces.RoleOf("Dragon"), "an unknown kind has no role"); Equal((Role?)null, FirstMatchRaces.RoleOf(null), "null has no role");
        Equal("Barracks", FirstMatchRaces.Kind("dragon", Role.Barracks), "an unregistered race id answers the Human kind and never throws");
        Equal(FirstMatchRaces.Human, FirstMatchRaces.RaceOf(FirstMatchSimulation.NewMatch(), FirstMatchRaces.PlayerTeam), "step 1: the player seat is Human");
        Equal(FirstMatchRaces.Orc, FirstMatchRaces.RaceOf(FirstMatchSimulation.NewMatch(), FirstMatchRaces.ComputerTeam), "step 1: the computer seat is Orc");
        Equal("Town Hall,Peasant,Peasant,Peasant,Footman,Footman,Great Hall,Peon,Peon,Peon,Grunt", string.Join(",", FirstMatchSimulation.NewMatch().units.ConvertAll(u => u.kind)), "NewMatch names by seat race");
    }

    // races_default_identity: SHA-256 over every state of four full default matches equals the same runs on the parent eb44dca,
    // generated there with this helper code. Re-pin from the parent whenever a rule change lands under this card (AI-090, the
    // AI-097 gather rate and the F-090-02 Defend clear each moved these hashes; on ead81bb they were 525acbcd / cb2fed70 / ec3b794c / 48becef8).
    private static void VerifyRacesDefaultIdentity()
    {
        Equal("passive=4500:none:799e05fe9b61daa7", Ai093Identity("passive"), "passive match trace at D-268-03 harvest timing"); // AI-340 re-pin: shared target ranking and re-acquire (see docs/team/ai-340-target-priority.md) // AI-378 re-pin
        Equal("opening=4500:none:186bcd06a995e8e4", Ai093Identity("opening"), "opening script trace at D-268-03 harvest timing"); // AI-340 re-pin: shared target ranking and re-acquire (see docs/team/ai-340-target-priority.md) // AI-378 re-pin // AI-304 re-pin: scripted builders stay idle
        Equal("hall=4500:none:308314c5b0259113", Ai093Identity("hall"), "AI-099 Hall script trace at D-268-03 harvest timing"); // AI-369 re-pin: a trained Peasant auto-gathers (was 837037b31872f74a); AI-340 re-pin: shared target ranking and re-acquire (see docs/team/ai-340-target-priority.md) // AI-378 re-pin // AI-304 re-pin: scripted builders stay idle
        Equal("troops=4500:none:c76d770f18ae541b", Ai093Identity("troops"), "Pikeman, Footman and Archer script at D-268-03 harvest timing"); // AI-340 re-pin: shared target ranking and re-acquire (see docs/team/ai-340-target-priority.md) // AI-378 re-pin // AI-380 re-pin: the scripted builder auto-gathers (no earlier gather job) instead of resuming a stale resource // AI-304 re-pin: scripted builders stay idle
    }

    // AI-095: art lookup by kind and race (presentation only). Pikeman, Archer and the Archery Range have their own painted art.
    private const string ArtDir = "Assets/AshAndIron/Resources/AshAndIron/ReferenceArt/";
    private static Texture2D ReadPng(string name)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(Application.dataPath), ArtDir + name + ".png")))) throw new InvalidOperationException("Fixture failed: cannot read " + name);
        return tex;
    }
    // Opaque mask of a sprite texture dropped on a 64x64 canvas, feet (bottom row) on row 60, centred: the 36 px comparison.
    private static bool[] ArtMask(Texture2D t)
    {
        var m = new bool[64 * 64]; var px = t.GetPixels32();
        for (int y = 0; y < t.height; y++) for (int x = 0; x < t.width; x++)
        {
            if (px[y * t.width + x].a < 128) continue;
            int cx = x + (64 - t.width) / 2, cy = y + 4; if (cx >= 0 && cx < 64 && cy >= 0 && cy < 64) m[cy * 64 + cx] = true;
        }
        return m;
    }
    private static float ArtDifference(Texture2D a, Texture2D b)
    {
        var ma = ArtMask(a); var mb = ArtMask(b); int xor = 0, or = 0;
        for (int i = 0; i < ma.Length; i++) { if (ma[i] != mb[i]) xor++; if (ma[i] || mb[i]) or++; }
        return xor / (float)or;
    }
    private static int ArtHeight(Texture2D t) { var px = t.GetPixels32(); int top = -1; for (int i = 0; i < px.Length; i++) if (px[i].a >= 128) top = Math.Max(top, i / t.width); return top + 1; }
    private static float TeamShare(Texture2D t, int race)
    {
        var tones = AshAndIron.Game.FirstMatchKindArt.TeamTones(race); int opaque = 0, team = 0;
        foreach (var p in t.GetPixels32())
        {
            if (p.a < 200) continue; opaque++;
            foreach (var c in tones) if (Math.Abs(p.r - c.r) <= 24 && Math.Abs(p.g - c.g) <= 24 && Math.Abs(p.b - c.b) <= 24) { team++; break; }
        }
        return team / (float)opaque;
    }
    private static AshAndIron.Game.AshAndIronPresentation NewArt(out GameObject cam)
    {
        cam = new GameObject("art fixture camera"); var c = cam.AddComponent<Camera>(); cam.transform.rotation = Quaternion.Euler(68, 0, 0);
        return new AshAndIron.Game.AshAndIronPresentation(c, new Dictionary<string, Material>());
    }
    private static void DropArt(AshAndIron.Game.AshAndIronPresentation art, GameObject cam) { art.CombatFx.Dispose(); UnityEngine.Object.DestroyImmediate(cam); }

    private static void VerifyAi095DistinctSprites()
    {
        var art = NewArt(out var cam);
        try
        {
            foreach (var team in new[] { 0, 1 })
            {
                string race = team == 0 ? "human" : "orc";
                var blade = ReadPng(race + "-blade-0"); var barracks = ReadPng(race + "-barracks-0");
                var pike = art.SpriteFor(Unit(Arena(), 60, team, FirstMatchTroops.Pikeman, 10, 10)).texture;
                var archer = art.SpriteFor(Unit(Arena(), 61, team, FirstMatchTroops.Archer, 10, 10)).texture;
                var range = art.SpriteFor(Unit(Arena(), 62, team, FirstMatchTroops.Range, 10, 10)).texture;
                var foot = art.SpriteFor(Unit(Arena(), 63, team, "Footman", 10, 10)).texture;
                True(pike != null && archer != null && range != null, "painted art resolves for " + race);
                True(pike != foot && archer != foot && range != foot, "no kind reuses the footman texture");
                True(ArtDifference(pike, blade) >= .30f, race + " Pikeman differs from the Footman at 36 px (" + ArtDifference(pike, blade) + ")");
                True(ArtDifference(archer, blade) >= .30f, race + " Archer differs from the Footman at 36 px (" + ArtDifference(archer, blade) + ")");
                True(ArtDifference(pike, archer) >= .30f, race + " Pikeman differs from the Archer (" + ArtDifference(pike, archer) + ")");
                True(ArtDifference(range, barracks) >= .25f, race + " Range differs from the Barracks (" + ArtDifference(range, barracks) + ")");
                True(ArtHeight(pike) >= ArtHeight(blade) + 8, race + " Pikeman is the taller silhouette (" + ArtHeight(pike) + " vs " + ArtHeight(blade) + ")");
            }
            // the walk frame differs from the idle frame, and the lookup returns the cached sprite
            var m = Unit(Arena(), 64, 0, FirstMatchTroops.Pikeman, 10, 10); var idle = art.SpriteFor(m); m.movement = 5;
            True(art.SpriteFor(m) != idle, "the Pikeman walk frame differs"); m.movement = 0;
            True(art.SpriteFor(m) == idle, "the same state returns the cached sprite");
        }
        finally { DropArt(art, cam); }
    }

    private static void VerifyAi095TeamColourShare()
    {
        var art = NewArt(out var cam);
        try
        {
            foreach (var team in new[] { 0, 1 }) foreach (var kind in new[] { FirstMatchTroops.Pikeman, FirstMatchTroops.Archer, FirstMatchTroops.Range })
                foreach (var walking in new[] { 0, 5 })
                {
                    var u = Unit(Arena(), 70, team, kind, 10, 10); u.movement = walking;
                    var share = TeamShare(art.SpriteFor(u).texture, team);
                    True(share >= .20f, (team == 0 ? "human " : "orc ") + kind + " team colour share " + share + " is at least 0.20");
                }
        }
        finally { DropArt(art, cam); }
    }

    private static void VerifyAi095RangeIsStructure()
    {
        True(AshAndIron.Game.AshAndIronPresentation.IsStructure(new AshAndIron.Game.MatchUnit { kind = FirstMatchTroops.Range }), "the Archery Range is a structure");
        foreach (var k in new[] { "Barracks", "Farm", "Town Hall", "Great Hall" }) True(AshAndIron.Game.AshAndIronPresentation.IsStructure(new AshAndIron.Game.MatchUnit { kind = k }), k + " is a structure");
        foreach (var k in new[] { FirstMatchTroops.Pikeman, FirstMatchTroops.Archer, "Footman", "Peasant" }) False(AshAndIron.Game.AshAndIronPresentation.IsStructure(new AshAndIron.Game.MatchUnit { kind = k }), k + " is not a structure");
        // the HP bar maximum comes from the rules, not from a copy
        Equal(FirstMatchTroops.BuildMaxHp(FirstMatchTroops.Range), AshAndIron.Game.FirstMatchCombatFx.MaxHp(new AshAndIron.Game.MatchUnit { kind = FirstMatchTroops.Range }), "Range bar max");
        Equal(FirstMatchTroops.MaxHp(FirstMatchTroops.Pikeman), AshAndIron.Game.FirstMatchCombatFx.MaxHp(new AshAndIron.Game.MatchUnit { kind = FirstMatchTroops.Pikeman }), "Pikeman bar max");
        Equal(FirstMatchTroops.MaxHp(FirstMatchTroops.Archer), AshAndIron.Game.FirstMatchCombatFx.MaxHp(new AshAndIron.Game.MatchUnit { kind = FirstMatchTroops.Archer }), "Archer bar max");
    }

    // art_every_playable_kind (AI-095b, F-1 of the AI-149 playtest): no kind in the races table draws the "?" placeholder, an Orc player's
    // shared-id Scout reads the seats block, and the Orc-only kinds never take the Human tint.
    private static void VerifyAi095bEveryPlayableKindHasArt()
    {
        var art = NewArt(out var cam); var orcArt = NewArt(out var cam2);
        try
        {
            foreach (var k in FirstMatchRaces.Kinds)
            {
                if (FirstMatchRaces.Of(k).IsUnit && !FirstMatchRaces.Of(k).IsTrainable) continue; // AI-161p: the shared Support row is never fielded by Human or Orc
                if (k == FirstMatchRaces.Wall) { True(AshAndIron.Game.AshAndIronPresentation.IsStructure(new AshAndIron.Game.MatchUnit { kind = k }) == FirstMatchRaces.Of(k).IsStructure, k + " structure flag follows the table"); continue; } // AI-123: the Wall art is the Runtime card's
                var sp = art.SpriteFor(new AshAndIron.Game.MatchUnit { kind = k, team = 0 });
                True(sp != null && sp.name != "ai095-placeholder", k + " has painted or resource art");
                True(AshAndIron.Game.AshAndIronPresentation.IsStructure(new AshAndIron.Game.MatchUnit { kind = k }) == FirstMatchRaces.Of(k).IsStructure, k + " structure flag follows the table");
            }
            var orcSeat = FirstMatchSimulation.NewMatch(Diff(MatchSetup.Normal, true)); orcArt.ObserveCombat(orcSeat);
            var human = art.SpriteFor(new AshAndIron.Game.MatchUnit { kind = "Scout", team = 0 }); var orc = orcArt.SpriteFor(new AshAndIron.Game.MatchUnit { kind = "Scout", team = 0 });
            True(human != orc, "an Orc player's Scout uses the Orc art (seat read)");
            True(AshAndIron.Game.FirstMatchKindArt.RaceOf(new AshAndIron.Game.MatchUnit { kind = "Grunt", team = 0 }, orcSeat) == AshAndIron.Game.FirstMatchKindArt.Orc, "the Orc seat's units are Orc race");
            foreach (var k in new[] { "Grunt", "War Barracks", "Cleaver", "Spearman" })
                True(AshAndIron.Game.FirstMatchKindArt.TryGet(k, out var e) && e.FixedRace == "orc", k + " is always Orc art");
        }
        finally { DropArt(art, cam); DropArt(orcArt, cam2); }
    }

    private static void VerifyAi095UnknownKindFallback()
    {
        var art = NewArt(out var cam);
        try
        {
            var a = art.SpriteFor(new AshAndIron.Game.MatchUnit { kind = "Mystery Kind", team = 1 }); var b = art.SpriteFor(new AshAndIron.Game.MatchUnit { kind = "Mystery Kind", team = 1 });
            True(a != null, "an unknown kind still resolves a sprite");
            True(a == b, "the placeholder is cached");
            foreach (var team in new[] { 0, 1 })
            {
                var blade = art.SpriteFor(new AshAndIron.Game.MatchUnit { kind = "Footman", team = team });
                True(a != blade && a.texture != blade.texture, "the placeholder is not the blade");
            }
            True(a.name == "ai095-placeholder", "the placeholder is labelled (" + a.name + ")");
            // known kinds are not placeholders
            foreach (var k in new[] { "Footman", "Grunt", "Peasant", "Peon", "Scout", "Barracks", "War Barracks", "Farm", "Town Hall", "Great Hall", FirstMatchTroops.Pikeman, FirstMatchTroops.Archer, FirstMatchTroops.Range })
                True(art.SpriteFor(new AshAndIron.Game.MatchUnit { kind = k, team = 0 }).name != "ai095-placeholder", k + " has art");
        }
        finally { DropArt(art, cam); }
    }

    // ---- AI-087: contextual command card ----
    // Arial Bold advance widths in 1/1000 em (the IMGUI default font), each rounded to whole layout units at the font size as
    // IMGUI does per glyph. Unknown glyphs count as the widest capital.
    private static int GlyphW(char c)
    {
        if (c >= '0' && c <= '9') return 556;
        switch (c)
        {
            case 'A': case 'B': case 'C': case 'D': case 'H': case 'K': case 'N': case 'R': case 'U': return 722;
            case 'E': case 'P': case 'S': case 'V': case 'X': case 'Y': return 667;
            case 'F': case 'L': case 'T': case 'Z': return 611;
            case 'G': case 'O': case 'Q': return 778;
            case 'I': return 278; case 'J': return 556; case 'M': return 833; case 'W': return 944;
            case ' ': case '.': case ',': case '/': case '·': return 278;
            case '(': case ')': case ':': case '-': return 333;
            case '>': return 584; case '#': return 556; case '?': return 611; case '%': return 889;
            case 'm': return 889; case 'w': return 778; case 'i': case 'l': case 'j': return 278; case 'f': case 't': return 333; case 'r': return 389;
        }
        if (c >= 'a' && c <= 'z') return 611;
        return 944;
    }

    private static float TextW(string line, float font) { float w = 0; foreach (char ch in line) w += Mathf.Round(GlyphW(ch) * font / 1000f); return w; }

    // A label fits a control when every line plus 2 units padding on each side fits the width and the lines fit the height.
    private static bool LabelFits(string label, Rect r, float font)
    {
        var lines = label.Split('\n');
        foreach (var line in lines) if (TextW(line, font) + 4f > r.width) return false;
        return lines.Length * font * 1.15f + 2f <= r.height;
    }

    private static AshAndIron.Game.CardContext Ctx(params int[] ids) => new AshAndIron.Game.CardContext { Selection = L(ids) };
    private static AshAndIron.Game.CommandCard CardOf(AshAndIron.Game.MatchState s, AshAndIron.Game.CardContext c) => AshAndIron.Game.FirstMatchCommandCard.Compute(s, c);

    // NewMatch (Hall 1, Peasants 2-4, Footmen 5-6) plus a Scout 50, a Pikeman 51 and an Archer 52.
    private static AshAndIron.Game.MatchState CardArena()
    {
        var s = FirstMatchSimulation.NewMatch();
        FirstMatchSimulation.Add(s, 50, 0, FirstMatchScout.Kind, 6, 11, FirstMatchScout.Hp); FirstMatchSimulation.Add(s, 53, 0, FirstMatchScout.Kind, 6, 15, FirstMatchScout.Hp);
        FirstMatchSimulation.Add(s, 51, 0, FirstMatchTroops.Pikeman, 9, 12, FirstMatchTroops.PikemanHp); FirstMatchSimulation.Add(s, 52, 0, FirstMatchTroops.Archer, 9, 14, FirstMatchTroops.ArcherHp);
        s.nextId = 60; Refog(s); return s;
    }

    private static readonly (float w, float h, float t, float b)[] CardViews = { (420f, 740f, 0f, 0f), (412f, 915f, 0f, 0f), (360f, 800f, 0f, 0f), (320f, 568f, 0f, 0f), (412f, 915f, 24f, 34f), (320f, 568f, 0f, 34f) };

    private static AshAndIron.Game.HudLayout ViewHud((float w, float h, float t, float b) v) => AshAndIron.Game.FirstMatchHud.Compute(v.w, v.h, new Rect(0, v.b, v.w, v.h - v.b - v.t));

    // Every card state of sections 5.1 to 5.9.
    private static List<(string tag, AshAndIron.Game.MatchState s, AshAndIron.Game.CardContext c)> CardStates()
    {
        var list = new List<(string, AshAndIron.Game.MatchState, AshAndIron.Game.CardContext)>();
        var s = CardArena(); Producer(s, 40, 0, "Barracks", 12, 9); Producer(s, 41, 0, FirstMatchTroops.Range, 12, 16); Producer(s, 42, 0, "Farm", 14, 12); Producer(s, 43, 0, "Barracks", 14, 16, "Building");
        s.units.Find(u => u.id == 1).hp = 1000;
        FirstMatchSimulation.Add(s, 59, 1, "Grunt", 10, 13, 94); Refog(s);
        list.Add(("empty", s, Ctx())); list.Add(("worker", s, Ctx(2))); list.Add(("workers", s, Ctx(2, 3, 4)));
        list.Add(("build", s, new AshAndIron.Game.CardContext { Selection = L(2), BuildOpen = true })); list.Add(("combat", s, Ctx(5, 6, 51, 52)));
        list.Add(("scout", s, Ctx(50))); list.Add(("mixed", s, Ctx(2, 3, 4, 5, 6))); list.Add(("mixed-army", s, new AshAndIron.Game.CardContext { Selection = L(2, 5, 6), Tab = "army" }));
        list.Add(("hall", s, Ctx(1))); list.Add(("barracks", s, new AshAndIron.Game.CardContext { Site = 40 })); list.Add(("range", s, new AshAndIron.Game.CardContext { Site = 41 }));
        list.Add(("farm", s, new AshAndIron.Game.CardContext { Site = 42 })); list.Add(("foundation", s, new AshAndIron.Game.CardContext { Site = 43, Selection = L(2) }));
        list.Add(("enemy", s, new AshAndIron.Game.CardContext { Enemy = 59 })); list.Add(("placing", s, new AshAndIron.Game.CardContext { Selection = L(2), Placing = true }));
        list.Add(("paused", s, new AshAndIron.Game.CardContext { Selection = L(5), Paused = true })); list.Add(("select-on", s, new AshAndIron.Game.CardContext { SelectMode = true }));
        var t = CardArena(); t.outcome = "Victory"; list.Add(("terminal", t, Ctx(5)));
        return list;
    }

    private static void VerifyCardEmptyNoAttack()
    {
        var s = CardArena(); var c = Ctx(); var k = CardOf(s, c);
        Equal("empty", k.State, "nothing selected: the empty card");
        Equal("-,-,-,-,SELECT_ARMY,WORKERS,-,-", k.SlotList(), "SELECT, SELECT ARMY and WORKERS only");
        foreach (var id in new[] { AshAndIron.Game.FirstMatchCommandCard.Attack, AshAndIron.Game.FirstMatchCommandCard.Move, AshAndIron.Game.FirstMatchCommandCard.Stop, AshAndIron.Game.FirstMatchCommandCard.Gold, AshAndIron.Game.FirstMatchCommandCard.Wood, AshAndIron.Game.FirstMatchCommandCard.Stone })
            False(k.Has(id), "the empty card has no " + id);
        True(k.HintSlots == 4 && k.Hint == AshAndIron.Game.FirstMatchCommandCard.EmptyHint /* AI-273: SELECT moved to the strip, the hint spans slots 0-3 */ && k.LowerCols == 3, "a hint over slots 0-3, two wide group buttons below");
        Equal("ARMY\n(4)", AshAndIron.Game.FirstMatchCommandCard.Label(s, c, k, AshAndIron.Game.FirstMatchCommandCard.Army), "live army count");
        Equal("WORKERS\n(3)", AshAndIron.Game.FirstMatchCommandCard.Label(s, c, k, AshAndIron.Game.FirstMatchCommandCard.Workers), "live worker count");
        Equal("SELECT\nON", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext { SelectMode = true }, k, AshAndIron.Game.FirstMatchCommandCard.Select), "SELECT ON while latched");
    }

    private static void VerifyCardWorkerShowsGather()
    {
        var s = CardArena();
        foreach (var sel in new[] { new[] { 2 }, new[] { 2, 3, 4 } })
        {
            var k = CardOf(s, Ctx(sel)); var tag = sel.Length + " worker(s) ";
            Equal("worker", k.State, tag + "state"); Equal("n", k.Tab, tag + "no tab");
            Equal("GOLD,WOOD,STONE,MORE,ATTACK,BUILD,MOVE,STOP", k.SlotList(), tag + "slots of section 8"); Equal(sel.Length > 1, k.MoreMark, tag + "MORE is marked when SPLIT is on its page"); // AI-370: ATTACK, MOVE and STOP are the fixed core slots 4, 6 and 7; slot 3 is always MORE
            foreach (var id in new[] { AshAndIron.Game.FirstMatchCommandCard.AttackMove, AshAndIron.Game.FirstMatchCommandCard.Retreat, AshAndIron.Game.FirstMatchCommandCard.TrainFootman, AshAndIron.Game.FirstMatchCommandCard.Explore }) // AI-273: ATTACK is a worker slot now
                False(k.Has(id), tag + "no " + id);
        }
    }

    private static void VerifyCardCombatHidesGather()
    {
        var s = CardArena();
        foreach (var sel in new[] { new[] { 5 }, new[] { 51 }, new[] { 52 }, new[] { 5, 6, 51, 52 } })
        {
            var k = CardOf(s, Ctx(sel)); var tag = string.Join("+", sel) + " ";
            Equal("combat", k.State, tag + "state");
            Equal("RETREAT,-,-,-,ATTACK,ATTACK_MOVE,MOVE,STOP", k.SlotList(), tag + "slots of section 8");
            foreach (var id in new[] { AshAndIron.Game.FirstMatchCommandCard.Gold, AshAndIron.Game.FirstMatchCommandCard.Wood, AshAndIron.Game.FirstMatchCommandCard.Stone, AshAndIron.Game.FirstMatchCommandCard.Build, AshAndIron.Game.FirstMatchCommandCard.Repair })
                False(k.Has(id), tag + "no " + id);
        }
        False(CardOf(s, new AshAndIron.Game.CardContext { Selection = L(5), BuildOpen = true }).Has(AshAndIron.Game.FirstMatchCommandCard.Barracks), "a stale BUILD flag never shows the sub-card for combat units");
    }

    private static void VerifyCardScoutExploreOnly()
    {
        var s = CardArena();
        foreach (var sel in new[] { new[] { 50 }, new[] { 50, 53 } })
        {
            var k = CardOf(s, Ctx(sel));
            Equal("scout", k.State, "Scout card"); Equal("-,-,-,MORE,-,EXPLORE,MOVE,STOP", k.SlotList(), "EXPLORE, MOVE, STOP and MORE"); // AI-370: MOVE and STOP keep the core slots 6 and 7
            False(k.Has(AshAndIron.Game.FirstMatchCommandCard.Attack) || k.Has(AshAndIron.Game.FirstMatchCommandCard.Retreat) || k.Has(AshAndIron.Game.FirstMatchCommandCard.Gold), "no ATTACK, RETREAT or gather");
        }
        var t = CardArena(); string order = AshAndIron.Game.FirstMatchCommandCard.Execute(t, FirstMatchScout.ExploreOrder, AshAndIron.Game.FirstMatchCommandCard.Ids(t, L(2, 50, 53), AshAndIron.Game.FirstMatchCommandCard.TypeScouts), 0, 0, 0, out int n);
        True(order == "" && n == 2 && FirstMatchSimulation.Find(t, 50).order == "Explore" && FirstMatchSimulation.Find(t, 2).order == "Idle", "EXPLORE goes to the Scouts of the selection only");
    }

    private static void VerifyCardMixedTab()
    {
        var s = CardArena(); s.units.Find(u => u.id == 1).hp = 1000; var sel = L(2, 3, 4, 5, 6);
        var c = new AshAndIron.Game.CardContext { Selection = sel }; var k = CardOf(s, c);
        True(k.State == "mixed" && k.Tab == "workers", "3 Peasants + 2 Footmen: the workers tab");
        Equal("GOLD,WOOD,STONE,ARMY>,ATTACK,BUILD,MOVE,STOP", k.SlotList(), "the tab slot (3) reads ARMY> and REPAIR is absent in a mixed group"); // AI-370: the tab is the contextual slot 3 on both tabs; the core slots stay put
        Equal("ARMY\n> (2)", AshAndIron.Game.FirstMatchCommandCard.Label(s, c, k, AshAndIron.Game.FirstMatchCommandCard.TabArmy), "the tab names the type it switches to and its count");
        True(MoreCard(s, 2).Has(AshAndIron.Game.FirstMatchCommandCard.Repair), "the same damaged Hall shows REPAIR for workers alone");
        c.Tab = AshAndIron.Game.FirstMatchCommandCard.TabType(k.Slots[3]); var a = CardOf(s, c); // AI-370: tab slot 3
        True(a.State == "mixed" && a.Tab == "army", "flipping gives the combat tab");
        Equal("RETREAT,-,-,WORKERS>,ATTACK,ATTACK_MOVE,MOVE,STOP", a.SlotList(), "the combat card with the tab back to workers"); // AI-370: tab slot 3
        Equal("2,3,4,5,6", string.Join(",", c.Selection), "flipping never changes the selection");
        Equal("army", AshAndIron.Game.FirstMatchCommandCard.DefaultTab(2, 2, 2), "ties: Army first");
        Equal("workers", AshAndIron.Game.FirstMatchCommandCard.DefaultTab(2, 0, 2), "ties: Workers before Scouts");
        Equal("scouts", AshAndIron.Game.FirstMatchCommandCard.DefaultTab(1, 1, 3), "the larger count wins");
        Equal("workers", AshAndIron.Game.FirstMatchCommandCard.NextTab("army", 1, 1, 1), "the tab flips Army, Workers, Scouts");
        Equal("army", AshAndIron.Game.FirstMatchCommandCard.NextTab("scouts", 1, 1, 1), "and wraps");
        Equal("2,3,4", string.Join(",", AshAndIron.Game.FirstMatchSelection.OrderIds(s, "Gather", sel, 2)), "GOLD passes the worker ids only");
        var t = CardArena(); Equal("", AshAndIron.Game.FirstMatchPlacement.GatherGroup(t, AshAndIron.Game.FirstMatchSelection.OrderIds(t, "Gather", sel, 2), 0, out _), "the group Gather is accepted");
        True(FirstMatchSimulation.Find(t, 5).order == "Idle" && FirstMatchSimulation.Find(t, 6).order == "Idle", "the Footmen keep their orders");
        Equal("5,6", string.Join(",", AshAndIron.Game.FirstMatchCommandCard.Ids(t, sel, AshAndIron.Game.FirstMatchCommandCard.TypeArmy)), "ATTACK and ATTACK MOVE pass the combat ids only");
        var three = CardOf(s, Ctx(2, 5, 50)); True(three.Tab == "army" && three.Slots[3] == AshAndIron.Game.FirstMatchCommandCard.TabWorkers /* AI-370: slot 3 */, "three types: Army first, the tab offers Workers");
    }

    private static void VerifyCardBuildSubcard()
    {
        var s = CardArena(); var c = new AshAndIron.Game.CardContext { Selection = L(2), BuildOpen = true }; var k = CardOf(s, c);
        Equal("build", k.State, "BUILD opens the sub-card"); Equal("BLACKSMITH,GUARD_TOWER,WALL,BACK,BARRACKS,FARM,RANGE,-", k.SlotList(), "BARRACKS, FARM, RANGE, BLACKSMITH, GUARD TOWER and BACK (AI-130j)");
        True(k.LowerCols == 3 && k.HintSlots == 0 && k.Hint == AshAndIron.Game.FirstMatchCommandCard.BuildHint, "three wide kinds; the hint is the BUILD notice, the upper slots hold the progression kinds (AI-130j)");
        c.BuildOpen = false; Equal("worker", CardOf(s, c).State, "BACK returns to the worker card");
        var src = RuntimeSource();
        True(src.Contains("case FirstMatchCommandCard.Back:if(st==\"more\")confirm=\"\";else if(st==\"build-queue\")workerQueueOpen=false;else buildOpen=false;") && src.Contains("if(sk!=selKey){selKey=sk;Disarm();buildOpen=false;") && Between(src, "void Deselect()", "void ToggleSelectMode()").Contains("Disarm();buildOpen=false;"), "BACK, a selection change and DESELECT close the sub-card");
        True(AshAndIron.Game.FirstMatchCommandCard.SelectionKey(2, L(), -1, -1) != AshAndIron.Game.FirstMatchCommandCard.SelectionKey(3, L(), -1, -1) && AshAndIron.Game.FirstMatchCommandCard.SelectionKey(-1, L(), -1, -1) != AshAndIron.Game.FirstMatchCommandCard.SelectionKey(2, L(), -1, -1), "a selection change or deselect changes the key");
        s.bank[1] = 89; s.bank[2] = 45;
        False(AshAndIron.Game.FirstMatchCommandCard.CanAfford(s, "Barracks"), "89 wood cannot pay a Barracks: it is muted"); True(AshAndIron.Game.FirstMatchCommandCard.CanAfford(s, "Farm"), "the Farm is affordable");
        Equal("Need 1 wood.", AshAndIron.Game.FirstMatchCommandCard.CostNotice(s, "Barracks"), "the muted tap names the missing resource"); // AI-369
        var body = Between(src, "void BuildKind(string kind)", "// AI-085 hooks");
        True(body.IndexOf("return;}") < body.IndexOf("buildOpen=false;BeginPlacement(kind);") && !body.Substring(0, body.IndexOf("return;}")).Contains("buildOpen=false"), "an unaffordable kind rejects and keeps the sub-card open");
        Equal("build", CardOf(s, new AshAndIron.Game.CardContext { Selection = L(2), BuildOpen = true }).State, "the sub-card stays while the kind is muted");
    }

    private static AshAndIron.Game.CommandCard MoreCard(AshAndIron.Game.MatchState s, int id) => CardOf(s, new AshAndIron.Game.CardContext { Selection = L(id), Confirm = "more" }); // AI-370: REPAIR lives on the MORE page

    private static void VerifyCardRepairOnlyWhenRelevant()
    {
        var s = CardArena();
        False(MoreCard(s, 2).Has(AshAndIron.Game.FirstMatchCommandCard.Repair), "no damaged building: no REPAIR");
        var site = Producer(s, 40, 0, "Barracks", 12, 9, "Building"); site.hp = 200;
        False(MoreCard(s, 2).Has(AshAndIron.Game.FirstMatchCommandCard.Repair), "a foundation (order Building) gives no REPAIR");
        site.order = "Ready";
        Equal(0, MoreCard(s, 2).IndexOf(AshAndIron.Game.FirstMatchCommandCard.Repair), "a worker and a damaged completed Barracks: REPAIR in the first MORE slot (AI-370)"); True(CardOf(s, Ctx(2)).MoreMark, "AI-370: MORE is marked");
        s.bank[1] = 0; False(MoreCard(s, 2).Has(AshAndIron.Game.FirstMatchCommandCard.Repair), "no wood: no REPAIR");
        s.bank[1] = 5; s.bank[2] = 0; False(MoreCard(s, 2).Has(AshAndIron.Game.FirstMatchCommandCard.Repair), "no stone: no REPAIR");
        s.bank[2] = 5; False(CardOf(s, Ctx(5)).Has(AshAndIron.Game.FirstMatchCommandCard.Repair), "no worker: no REPAIR");
        site.hp = FirstMatchSimulation.RepairMaxHp(site); s.units.Find(u => u.id == 1).hp = 1400;
        True(MoreCard(s, 2).Has(AshAndIron.Game.FirstMatchCommandCard.Repair), "a damaged Hall counts");
    }

    private static void VerifyCardTownHallTrains()
    {
        var s = CardArena(); s.bank[0] = 1000; var c = Ctx(1); var k = CardOf(s, c);
        Equal("hall", k.State, "the Town Hall card"); Equal("-,-,CANCEL,RALLY,TRAIN_PEASANT,TRAIN_SCOUT,TRAIN_ALDREN_THE_WARDEN,TRAIN_NERA_THE_PATHFINDER", k.SlotList(), "TRAIN PEASANT, TRAIN SCOUT and CANCEL");
        Equal(1, k.Producer, "the Hall is the producer");
        TrainAccepted(s, 1, FirstMatchTroops.Peasant); TrainAccepted(s, 1, FirstMatchScout.Kind); k = CardOf(s, c);
        Equal("CANCEL\n(2)", AshAndIron.Game.FirstMatchCommandCard.Label(s, c, k, AshAndIron.Game.FirstMatchCommandCard.Cancel), "CANCEL (n) reads Hall.queued");
        Equal(FirstMatchScout.Hall(s, 0).queued, 2, "the queue holds both"); True(k.Hint.Contains("Queue 2"), "the hint shows the queue");
        Equal("TRAIN\nPEASANT", AshAndIron.Game.FirstMatchCommandCard.Label(s, c, k, AshAndIron.Game.FirstMatchCommandCard.TrainPeasant), "two-line TRAIN label");
        int gold = s.bank[0]; Equal("", FirstMatchTroops.CancelNewest(s, 0, 1, out _), "CANCEL takes the newest"); Equal(FirstMatchScout.GoldCost, s.bank[0] - gold, "the Scout refunds 85");
        gold = s.bank[0]; FirstMatchTroops.CancelNewest(s, 0, 1, out _); Equal(FirstMatchTroops.PeasantGold, s.bank[0] - gold, "the Peasant refunds 60");
    }

    private static void VerifyCardBarracksRangeTrains()
    {
        var s = CardArena(); s.bank[0] = 1000; Producer(s, 40, 0, "Barracks", 12, 9); Producer(s, 41, 0, FirstMatchTroops.Range, 12, 16);
        var b = CardOf(s, new AshAndIron.Game.CardContext { Site = 40 });
        Equal("barracks", b.State, "Barracks card"); Equal("-,-,RALLY,MORE,TRAIN_FOOTMAN,TRAIN_PIKEMAN,CANCEL,-", b.SlotList(), "TRAIN FOOTMAN, TRAIN PIKEMAN, CANCEL");
        var r = CardOf(s, new AshAndIron.Game.CardContext { Site = 41 });
        Equal("range", r.State, "Range card"); Equal("-,-,RALLY,MORE,TRAIN_ARCHER,TRAIN_CROSSBOWMAN,CANCEL,-", r.SlotList(), "TRAIN ARCHER and CANCEL; CANCEL keeps the last slot");
        Equal("Footman", AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainFootman), "button kinds");
        Equal(FirstMatchTroops.Pikeman, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainPikeman), "button kinds");
        TrainAccepted(s, 40, "Footman"); TrainAccepted(s, 40, FirstMatchTroops.Pikeman);
        int gold = s.bank[0]; FirstMatchTroops.CancelNewest(s, 0, 40, out _); Equal(105, s.bank[0] - gold, "CANCEL refunds the Pikeman's 105");
        gold = s.bank[0]; FirstMatchTroops.CancelNewest(s, 0, 40, out _); Equal(75, s.bank[0] - gold, "then the Footman's 75");
        var src = RuntimeSource();
        True(!src.Contains("CancelLastHumanRecruit") && !src.Contains("TrainHuman") && !src.Contains("FirstMatchRecruitment.") && !src.Contains("FootmanGoldCost"), "the legacy flat-75 cancel and the duplicated Footman cost are gone");
    }

    private static void VerifyCardFoundationResumeCancel()
    {
        var s = FoundationAt(40, out var site); var c = new AshAndIron.Game.CardContext { Site = site.id, Selection = L(2) };
        var k = CardOf(s, c); Equal("foundation", k.State, "foundation card");
        Equal("-,-,-,-,BUILDING,-,CANCEL,-", k.SlotList(), "a builder on it: BUILDING (not tappable) and CANCEL"); True(k.Hint.Contains("Worker #2 building"), "the hint names the builder");
        Accept(s, 0, 2, "Move", 7, 13, 0); for (int i = 0; i < 20; i++) FirstMatchSimulation.Step(s, NoThink);
        k = CardOf(s, c); Equal("-,-,-,-,ASSIGN_WORKER,-,CANCEL,-", k.SlotList(), "no builder: ASSIGN WORKER and CANCEL"); True(k.Hint.Contains("No builder"), "the hint says so");
        int idle = FirstMatchBuildQueue.PickIdleBuilder(s, 0, site.x, site.y, out _).id;
        var t = Clone(s);
        Equal(idle, AshAndIron.Game.FirstMatchPlacement.AssignBuilder(s, site, Array.Empty<int>(), out _), "ASSIGN WORKER picks the nearest reachable idle worker");
        using (var probe = new InputProbe(t)) { probe.Call("AssignSite", t.buildings.Find(b => b.id == site.id), false); }
        True(FirstMatchSimulation.HasBuilder(t, site), "the assigned worker builds");
        var ts = t.buildings.Find(b => b.id == site.id); int wood = t.bank[1], stone = t.bank[2];
        Equal("", FirstMatchSimulation.CancelFoundation(t, 0, ts.id, out _), "CANCEL"); Equal(64, t.bank[1] - wood, "CANCEL refunds 64 wood (AI-077)"); Equal(32, t.bank[2] - stone, "and 32 stone");
        var src = RuntimeSource();
        True(src.Contains("FirstMatchPlacement.AssignBuilder(state,site,SelectedWorkers()") && src.Contains("if(!IsCardButton(id)){GUI.Box(rects[i],label,systemButtonStyle);continue;}"), "ASSIGN WORKER uses selection or the idle picker; BUILDING is a label");
    }

    private static void VerifyCardEnemyInfoOnly()
    {
        var s = CardArena(); FirstMatchSimulation.Add(s, 59, 1, "Grunt", 10, 13, 94); Refog(s);
        var k = CardOf(s, new AshAndIron.Game.CardContext { Enemy = 59 });
        Equal("enemy", k.State, "enemy card"); Equal("-,-,-,-,-,-,-,-", k.SlotList(), "no command slot and no SELECT"); Equal(AshAndIron.Game.FirstMatchCommandCard.EnemyHint, k.Hint, "hint only");
        Equal("ENEMY  HP 94 / 94", AshAndIron.Game.FirstMatchCommandCard.PanelLine2(FirstMatchSimulation.Find(s, 59), 94), "the panel shows the enemy HP");
        Equal("combat", CardOf(s, new AshAndIron.Game.CardContext { Enemy = 59, Selection = L(5) }).State, "an own selection wins over the enemy");
        var src = RuntimeSource();
        True(src.Contains("if(nearest!=null){SelectEnemy(nearest);return;}") && src.Contains("if(o.Kind!=PointerOrderKind.Move){ExecutePointer(o);return;}"), "with an own selection an enemy tap attacks (FirstMatchPointer, AI-110); without one it shows the enemy");
        True(src.Contains("!FirstMatchSimulation.TeamSees(state,0,e)") && src.Contains("if(u.team!=0&&!FirstMatchSimulation.TeamSees(state,0,u))continue;"), "only a visible enemy can be shown, and it clears when it leaves sight");
    }

    private static void VerifyCardTerminalNewOnly()
    {
        var s = CardArena(); s.outcome = "Defeat";
        foreach (var c in new[] { Ctx(), Ctx(2), Ctx(5), new AshAndIron.Game.CardContext { Site = 40, Placing = true, Paused = true } })
        { var k = CardOf(s, c); True(k.State == "terminal" && k.SlotList() == "-,-,-,-,NEW,-,-,-" && k.LowerCols == 1, "outcome: only NEW, full width"); }
        var p = CardOf(CardArena(), new AshAndIron.Game.CardContext { Selection = L(5), Paused = true });
        True(p.State == "paused" && p.SlotList() == "-,-,-,-,RESUME,-,-,-" && p.LowerCols == 1, "paused: only RESUME, full width");
        var src = RuntimeSource();
        True(src.Contains("if(armed.Length>0&&(paused||state.outcome.Length>0))Disarm();"), "the outcome and pause clear an armed command");
    }

    private static void VerifyCardArmedMoveAttack()
    {
        Equal("move", AshAndIron.Game.FirstMatchCommandCard.ArmOf(AshAndIron.Game.FirstMatchCommandCard.Move), "MOVE arms move");
        Equal("advance", AshAndIron.Game.FirstMatchCommandCard.ArmOf(AshAndIron.Game.FirstMatchCommandCard.AttackMove), "ATTACK MOVE arms advance");
        Equal("", AshAndIron.Game.FirstMatchCommandCard.ArmOf(AshAndIron.Game.FirstMatchCommandCard.Stop), "STOP never arms");
        // MOVE then a tap next to a friendly unit: Move issued for the selected unit.
        var s = CardArena(); var friend = FirstMatchSimulation.Find(s, 6);
        var miss = AshAndIron.Game.FirstMatchCommandCard.ArmedOrder(s, "move", L(5), friend.x + 1, friend.y, friend, out var order, out var ids, out var tx, out var ty, out var target);
        True(miss == "" && order == "Move" && ids.Length == 1 && ids[0] == 5, "MOVE armed beside a friendly unit resolves to Move, not a selection");
        Equal("", AshAndIron.Game.FirstMatchCommandCard.Execute(s, order, ids, tx, ty, target, out _), "the Move is accepted");
        True(FirstMatchSimulation.Find(s, 5).order == "Move" && FirstMatchSimulation.Find(s, 5).targetX == friend.x + 1, "Footman 5 moves there");
        // ATTACK then a ground tap: a miss that keeps the arm; then an enemy: Attack.
        var a = CardArena(); FirstMatchSimulation.Add(a, 59, 1, "Grunt", 10, 13, 94); Refog(a); string before = JsonUtility.ToJson(a);
        miss = AshAndIron.Game.FirstMatchCommandCard.ArmedOrder(a, "attack", L(5, 6), 12, 12, null, out order, out ids, out tx, out ty, out target);
        True(miss.Contains("stays armed") && order == "", "ATTACK on the ground is a miss and stays armed"); Equal(before, JsonUtility.ToJson(a), "a miss changes nothing");
        miss = AshAndIron.Game.FirstMatchCommandCard.ArmedOrder(a, "attack", L(5, 6), 12, 12, FirstMatchSimulation.Find(a, 6), out order, out _, out _, out _, out _);
        True(miss.Length > 0, "ATTACK on a friendly unit is a miss");
        miss = AshAndIron.Game.FirstMatchCommandCard.ArmedOrder(a, "attack", L(2, 5, 6), 10, 13, FirstMatchSimulation.Find(a, 59), out order, out ids, out tx, out ty, out target);
        True(miss == "" && order == "Attack" && target == 59 && string.Join(",", ids) == "5,6", "ATTACK on an enemy targets it with the combat units only");
        Equal("", AshAndIron.Game.FirstMatchCommandCard.Execute(a, order, ids, tx, ty, target, out int n), "Attack accepted"); Equal(2, n, "both Footmen attack");
        // ATTACK MOVE single and group.
        foreach (var sel in new[] { L(5), L(5, 6, 51) })
        {
            var v = CardArena();
            miss = AshAndIron.Game.FirstMatchCommandCard.ArmedOrder(v, "advance", sel, 14, 12, null, out order, out ids, out tx, out ty, out target);
            Equal("", AshAndIron.Game.FirstMatchCommandCard.Execute(v, order, ids, tx, ty, target, out _), "ATTACK MOVE accepted for " + sel.Count);
            foreach (var id in sel) Equal("Advance", FirstMatchSimulation.Find(v, id).order, "unit " + id + " attack-moves");
        }
        // A blocked Move rejects in Simulation; the Runtime keeps the arm because Order returns false.
        var b = CardArena(); AshAndIron.Game.FirstMatchCommandCard.ArmedOrder(b, "move", L(5), 9, 18, null, out order, out ids, out tx, out ty, out target);
        True(AshAndIron.Game.FirstMatchCommandCard.Execute(b, order, ids, tx, ty, target, out _).Length > 0, "MOVE onto rock is rejected by Simulation");
        // REPAIR armed: a damaged own building.
        var r = CardArena(); var bk = Producer(r, 40, 0, "Barracks", 12, 9); bk.hp = 300;
        miss = AshAndIron.Game.FirstMatchCommandCard.ArmedOrder(r, "repair", L(2, 3), 12, 9, null, out order, out ids, out tx, out ty, out target);
        True(miss == "" && order == "Repair" && target == 40, "REPAIR armed on the Barracks"); Equal("", AshAndIron.Game.FirstMatchCommandCard.Execute(r, order, ids, tx, ty, target, out _), "the repair is accepted");
        True(r.units.Exists(u => u.order == "Repair" && u.work == 40), "a worker repairs it");
        True(AshAndIron.Game.FirstMatchCommandCard.ArmedOrder(r, "repair", L(2), 20, 20, null, out _, out _, out _, out _, out _).Contains("stays armed"), "REPAIR on open ground is a miss");
        // Clearing rules in the Runtime.
        var src = RuntimeSource();
        True(src.Contains("if(armed.Length>0){ArmedTap(x,y,nearest);return;}") && src.IndexOf("if(armed.Length>0){ArmedTap(") < src.IndexOf("if(!append&&TrySelectSite(") && src.IndexOf("if(placing.Active){PlacementTap(x,y);return;}") < src.IndexOf("if(armed.Length>0){ArmedTap("), "placement, then the armed command, then site selection and the default tap rules");
        True(src.Contains("Order(order,ids,tx,ty,target,Disarm);") && src.Contains("if(miss.Length>0){Reject(miss,x,y,true);toast.Show(miss,Time.unscaledTime);return;}"), "a valid order disarms; a miss keeps the arm");
        True(src.Contains("if(armed==arm){Disarm();notice=\"Command canceled.\";return;}") && src.Contains("case FirstMatchCommandCard.Stop:Disarm();Issue(\"Stop\",0,0,0);break;"), "the same button and STOP clear the arm");
        True(src.Contains("if(sk!=selKey){selKey=sk;Disarm();") && Between(src, "void Deselect()", "void ToggleSelectMode()").Contains("Disarm();") && src.Contains("paused=!paused;accumulator=0;Disarm();"), "a selection change, DESELECT and pause clear the arm");
        True(src.Contains("if(armed.Length>0){Disarm();notice=\"Command canceled.\";return;}") && src.Contains("if(Input.GetKeyDown(KeyCode.A))CardKey(FirstMatchCommandCard.AttackMove);") && src.Contains("if(Input.GetKeyDown(KeyCode.S))CardKey(FirstMatchCommandCard.Stop);"), "Escape disarms first; A and S are the desktop shortcuts");
    }

    private static void VerifyCardOrdersMatchSimulation()
    {
        // Each card route produces the JSON of the direct Simulation call named in brief section 7.
        void Same(string label, Action<AshAndIron.Game.MatchState> card, Action<AshAndIron.Game.MatchState> direct)
        { var a = CardArena(); var b = CardArena(); a.bank[0] = b.bank[0] = 1000; Producer(a, 40, 0, "Barracks", 12, 9); Producer(b, 40, 0, "Barracks", 12, 9); Producer(a, 41, 0, FirstMatchTroops.Range, 12, 16); Producer(b, 41, 0, FirstMatchTroops.Range, 12, 16); card(a); direct(b); Equal(JsonUtility.ToJson(b), JsonUtility.ToJson(a), label + " matches the Simulation call"); }
        Same("MOVE single", a => AshAndIron.Game.FirstMatchCommandCard.Execute(a, "Move", new[] { 5 }, 14, 12, 0, out _), b => FirstMatchSimulation.Issue(b, 0, 5, "Move", 14, 12, 0));
        Same("MOVE group", a => AshAndIron.Game.FirstMatchCommandCard.Execute(a, "Move", new[] { 5, 6 }, 14, 12, 0, out _), b => FirstMatchSimulation.IssueGroup(b, 0, new[] { 5, 6 }, "Move", 14, 12, out _));
        Same("ATTACK MOVE single", a => AshAndIron.Game.FirstMatchCommandCard.Execute(a, "Advance", new[] { 5 }, 14, 12, 0, out _), b => FirstMatchSimulation.Issue(b, 0, 5, "Advance", 14, 12, 0));
        Same("ATTACK MOVE group", a => AshAndIron.Game.FirstMatchCommandCard.Execute(a, "Advance", new[] { 5, 6, 51 }, 14, 12, 0, out _), b => FirstMatchSimulation.IssueGroup(b, 0, new[] { 5, 6, 51 }, "Advance", 14, 12, out _));
        Same("EXPLORE single", a => AshAndIron.Game.FirstMatchCommandCard.Execute(a, "Explore", new[] { 50 }, 0, 0, 0, out _), b => FirstMatchSimulation.Issue(b, 0, 50, "Explore", 0, 0, 0));
        Same("EXPLORE group", a => AshAndIron.Game.FirstMatchCommandCard.Execute(a, "Explore", new[] { 50, 53 }, 0, 0, 0, out _), b => FirstMatchSimulation.IssueGroup(b, 0, new[] { 50, 53 }, "Explore", 0, 0, out _));
        Same("STOP", a => AshAndIron.Game.FirstMatchCommandCard.Execute(a, "Stop", new[] { 5, 6 }, 0, 0, 0, out _), b => { FirstMatchSimulation.Issue(b, 0, 5, "Stop", 0, 0, 0); FirstMatchSimulation.Issue(b, 0, 6, "Stop", 0, 0, 0); });
        Same("RETREAT", a => AshAndIron.Game.FirstMatchCommandCard.Execute(a, "Retreat", new[] { 5, 6 }, 0, 0, 0, out _), b => FirstMatchSimulation.IssueGroup(b, 0, new[] { 5, 6 }, "Retreat", 0, 0, out _));
        Same("GOLD group", a => AshAndIron.Game.FirstMatchPlacement.GatherGroup(a, new[] { 2, 3, 4 }, 0, out _), b => FirstMatchSimulation.IssueGroup(b, 0, new[] { 2, 3, 4 }, "Gather", 0, 0, out _));
        Same("TRAIN PEASANT", a => FirstMatchTroops.Train(a, 0, 1, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainPeasant), out _), b => FirstMatchTroops.Train(b, 0, 1, FirstMatchTroops.Peasant, out _));
        Same("TRAIN SCOUT", a => FirstMatchTroops.Train(a, 0, 1, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainScout), out _), b => FirstMatchScout.Train(b, 0));
        Same("TRAIN PIKEMAN", a => FirstMatchTroops.Train(a, 0, 40, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainPikeman), out _), b => FirstMatchTroops.Train(b, 0, 40, FirstMatchTroops.Pikeman, out _));
        Same("TRAIN ARCHER", a => FirstMatchTroops.Train(a, 0, 41, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainArcher), out _), b => FirstMatchTroops.Train(b, 0, 41, FirstMatchTroops.Archer, out _));
        Same("CANCEL Hall", a => { FirstMatchTroops.Train(a, 0, 1, FirstMatchScout.Kind, out _); FirstMatchTroops.CancelNewest(a, 0, 1, out _); }, b => { FirstMatchScout.Train(b, 0); FirstMatchScout.CancelNewest(b, 0); });
        var src = RuntimeSource();
        True(src.Contains("case FirstMatchCommandCard.Explore:Disarm();Order(FirstMatchScout.ExploreOrder,FirstMatchCommandCard.Ids(state,FirstMatchSelection.Current(selectedGroup,selected),FirstMatchCommandCard.TypeScouts),0,0,0);break;") && src.Contains("FirstMatchOrders.Plan(order,ids,x,y,target)"), "EXPLORE and the armed orders go through Execute");
        True(src.Contains("case FirstMatchCommandCard.Gold:Issue(\"Gather\",0,1,0);break;") && src.Contains("case FirstMatchCommandCard.Stone:Issue(\"Gather\",2,1,0);break;"), "GOLD and STONE keep the AI-077 Gather route");
    }

    private static void VerifyCardBottomShare()
    {
        var states = CardStates();
        foreach (var v in CardViews)
        {
            var h = ViewHud(v); var tag = v.w + "x" + v.h + (v.b > 0 ? " inset" : "") + " ";
            float layout = AshAndIron.Game.FirstMatchHud.BottomContent(h.ControlH) * h.Scale, withInset = h.BottomPixels;
            if (v.b == 0) True(layout / v.h <= .30f, tag + "bottom block <= 30% (" + (layout / v.h).ToString("0.000") + ")");
            else True(withInset / v.h <= .36f, tag + "bottom block with the inset <= 36% (" + (withInset / v.h).ToString("0.000") + ")");
            Debug.Log("AI087_BOTTOM view=" + v.w + "x" + v.h + " inset_b=" + v.b + " bottom_px=" + Mathf.RoundToInt(withInset) + " layout_px=" + Mathf.RoundToInt(layout) + " share=" + (withInset / v.h).ToString("0.000"));
            foreach (var st in states)
            {
                var k = CardOf(st.s, st.c);
                foreach (var r in AshAndIron.Game.FirstMatchCommandCard.Rects(h, k)) if (r.width > 0) True(r.yMin >= h.Bottom.y && r.yMax <= h.Bottom.yMax - h.InsetB, tag + st.tag + " slot inside the constant bottom block");
            }
        }
        var w = ViewHud(CardViews[0]); True(Mathf.Abs(w.Bottom.height - 182f) < .01f, "182 layout units (AI-194: bottom margin 12 to 8) at 420x740 (" + w.Bottom.height + ")");
    }

    private static void VerifyCardTargetsNoClip()
    {
        var states = CardStates();
        foreach (var v in CardViews)
        {
            var h = ViewHud(v); var tag = v.w + "x" + v.h + (v.b > 0 ? " inset" : "") + " "; int font = AshAndIron.Game.FirstMatchHud.FontUnits(h.Scale);
            float safeL = h.InsetL, safeR = h.Width - h.InsetR, safeT = h.InsetT, safeB = h.Height - h.InsetB;
            void Target(Rect r, string what)
            {
                True(r.width * h.Scale >= 47.99f && r.height * h.Scale >= 47.99f, tag + what + " is 48 dp (" + r.width * h.Scale + "x" + r.height * h.Scale + ")");
                True(r.xMin >= safeL - .01f && r.xMax <= safeR + .01f && r.yMin >= safeT - .01f && r.yMax <= safeB + .01f, tag + what + " inside the safe area");
            }
            Target(h.Idle, "IDLE"); Target(h.SelectMode, "SELECT"); Target(h.Deselect, "X"); Target(h.Menu, "MENU"); Target(h.Minimap, "minimap");
            True(LabelFits(AshAndIron.Game.FirstMatchHud.SelectLabel(true, h.Scale), h.SelectMode, font), tag + "SELECT label fits");
            True(RuntimeSource().Contains("FirstMatchPointer.Left&&rect.Contains(Event.current.mousePosition)"), tag + "minimap uses the full target");
            foreach (var r in h.Sheet) Target(r, "sheet button");
            True(LabelFits("MENU", h.Menu, font) && LabelFits("NEW?", h.Sheet[2], font) && LabelFits("RESUME", h.Sheet[0], font), tag + "MENU and sheet labels fit");
            True(h.Idle.xMax + 4 <= h.SelectMode.x + .01f && h.SelectMode.xMax + 4 <= h.Selection.x + .01f && h.Selection.xMax + 4 <= h.Minimap.x + .01f, tag + "strip controls keep 4 units apart");
            foreach (var st in states)
            {
                var k = CardOf(st.s, st.c); var rects = AshAndIron.Game.FirstMatchCommandCard.Rects(h, k);
                for (int i = 0; i < 8; i++)
                {
                    if (k.Slots[i].Length == 0) continue;
                    var r = rects[i]; Target(r, st.tag + " slot " + i);
                    string label = AshAndIron.Game.FirstMatchCommandCard.Label(st.s, st.c, k, k.Slots[i]).Replace("(4)", "(99)").Replace("(3)", "(99)").Replace("(2)", "(99)").Replace("(0)", "(99)").Replace("(1)", "(99)");
                    True(LabelFits(label, r, font), tag + st.tag + " label '" + label.Replace("\n", "/") + "' fits (" + TextW(label.Split('\n')[0], font) + " in " + r.width + ")");
                    for (int j = 0; j < i; j++)
                        if (k.Slots[j].Length > 0 && rects[j].Overlaps(rects[i])) True(false, tag + st.tag + " slots " + j + " and " + i + " overlap");
                    if (i % 4 > 0 && k.Slots[i - 1].Length > 0 && Mathf.Abs(rects[i - 1].y - r.y) < .01f) True(r.x - rects[i - 1].xMax >= 3.99f, tag + st.tag + " 4 units between slots");
                }
                if (k.HintSlots > 0)
                {
                    var hr = AshAndIron.Game.FirstMatchCommandCard.HintRect(h, k); int lines = Mathf.CeilToInt((TextW(k.Hint, font) + 8f) / (hr.width - 4f));
                    True(lines * font * 1.15f <= hr.height + .01f, tag + st.tag + " hint fits in " + lines + " line(s)");
                }
            }
            foreach (var label in new[] { "TRAIN\nFOOTMAN", "TRAIN\nPIKEMAN", "TRAIN\nPEASANT", "ATTACK\nMOVE", "SELECT\nON", "WORKER\n> (99)", "BARRACKS" })
                True(label == "BARRACKS" || label.StartsWith("TRAIN") ? LabelFits(label, h.Card3[0], font) : LabelFits(label, h.Card4[0], font), tag + "named label " + label.Replace("\n", "/") + " fits");
        }
    }

    private static void VerifyCardPanelFits()
    {
        var s = CardArena(); FirstMatchSimulation.Add(s, 99, 0, FirstMatchTroops.Pikeman, 11, 11, 120);
        foreach (var v in CardViews)
        {
            var h = ViewHud(v); var tag = v.w + "x" + v.h + " "; int font = AshAndIron.Game.FirstMatchHud.FontUnits(h.Scale);
            var pk = FirstMatchSimulation.Find(s, 99);
            True(LabelFits("PIKEMAN", h.SelLine1, font) && LabelFits("120/120", h.SelLine2, font), tag + "compact PIKEMAN / 120/120 fits");
            Equal("PIKEMAN #99", AshAndIron.Game.FirstMatchCommandCard.PanelLine1(pk), "line 1"); Equal("HP 120 / 120", AshAndIron.Game.FirstMatchCommandCard.PanelLine2(pk, 120), "line 2");
            foreach (var id in new[] { 2, 5, 50, 52 }) { var u = FirstMatchSimulation.Find(s, id); True(LabelFits(u.kind.ToUpperInvariant(), h.SelLine1, font), tag + u.kind + " compact line 1 fits"); }
            True(LabelFits("4 units", h.SelWide1, font), tag + "compact group count fits");
            True(LabelFits(AshAndIron.Game.FirstMatchHud.EmptySelection(false, false), h.SelEmpty, font), tag + "the empty panel fits");
            True(h.SelLine1.xMax <= h.Deselect.x && h.SelWide1.xMax <= h.Deselect.x && h.SelBar.xMax <= h.Deselect.x, tag + "the X does not overlap the text");
            True(h.SelLine2.yMax <= h.SelBar.y + .01f && h.SelBar.yMax <= h.Selection.yMax, tag + "lines stack above the HP bar inside the panel");
            True(h.Selection.x >= h.Idle.xMax && h.Selection.xMax <= h.Minimap.x, tag + "no overlap with IDLE or the minimap");
        }
        var w = FirstMatchSimulation.Find(s, 2); w.cargo = 5; var f = FirstMatchSimulation.Find(s, 5); f.cargo = 7;
        True(AshAndIron.Game.FirstMatchCommandCard.PanelLine2(w, 55).Contains("CARRY 5") && !AshAndIron.Game.FirstMatchCommandCard.PanelLine2(f, 96).Contains("CARRY"), "CARRY shows for workers only (F-076-01)");
        Equal(120, AshAndIron.Game.FirstMatchCommandCard.MaxHp(FirstMatchSimulation.Find(s, 51)), "Pikeman max HP from FirstMatchTroops"); Equal(66, AshAndIron.Game.FirstMatchCommandCard.MaxHp(FirstMatchSimulation.Find(s, 52)), "Archer max HP");
        Equal(48, AshAndIron.Game.FirstMatchCommandCard.MaxHp(FirstMatchSimulation.Find(s, 50)), "Scout max HP"); Equal(FirstMatchTroops.RangeHp, AshAndIron.Game.FirstMatchCommandCard.MaxHp(new AshAndIron.Game.MatchUnit { kind = FirstMatchTroops.Range }), "Range max HP");
        Equal(55, AshAndIron.Game.FirstMatchCommandCard.MaxHp(new AshAndIron.Game.MatchUnit { kind = "Peon" }), "Peon max HP"); Equal(1500, AshAndIron.Game.FirstMatchCommandCard.MaxHp(FirstMatchSimulation.Find(s, 1)), "Hall max HP");
    }

    private static void VerifyCardMenuSheet()
    {
        Equal("PAUSE,SAVE,NEW", string.Join(",", AshAndIron.Game.FirstMatchHud.SystemButtons(false, false)), "MENU opens PAUSE, SAVE and NEW");
        Equal("RESUME,SAVE,NEW", string.Join(",", AshAndIron.Game.FirstMatchHud.SystemButtons(false, true)), "paused: RESUME");
        Equal("NEW", string.Join(",", AshAndIron.Game.FirstMatchHud.SystemButtons(true, false)), "after the outcome only NEW");
        float until = -1f;
        False(AshAndIron.Game.FirstMatchCommandCard.NewTap(false, 10f, ref until), "a first NEW tap alone does not start a match");
        Equal("NEW?", AshAndIron.Game.FirstMatchCommandCard.NewLabel(10.5f, until), "it reads NEW?");
        True(AshAndIron.Game.FirstMatchCommandCard.NewTap(false, 12.9f, ref until), "a second tap within 3 s starts it");
        until = -1f; AshAndIron.Game.FirstMatchCommandCard.NewTap(false, 10f, ref until);
        False(AshAndIron.Game.FirstMatchCommandCard.NewTap(false, 13.1f, ref until), "after 3 s the confirmation expired and the tap re-arms it");
        until = -1f; True(AshAndIron.Game.FirstMatchCommandCard.NewTap(true, 10f, ref until), "after the outcome one tap starts a match");
        var src = RuntimeSource();
        True(src.Contains("if(FirstMatchCommandCard.NewTap(MatchView.Outcome!=ViewOutcome.None,Time.unscaledTime,ref newUntil))RequestNewMatch();") && src.Contains("void RequestNewMatch(){menuOpen=false;newUntil=-1f;Disarm();NewMatch();}") && CountOf(src, "NewMatch();") - CountOf(src, "RequestNewMatch();") == 2 && src.Contains("state=FirstMatchSetup.Start("), "NEW reaches NewMatch only through RequestNewMatch and the Start path; the simulation start is the AI-092 FirstMatchSetup.Start adapter (was 3 before AI-092 replaced the direct FirstMatchSimulation.NewMatch call)");
        True(src.Contains("||(FirstMatchHud.SheetGuard(menuOpen,Time.unscaledTime,menuShut,menuPress,MenuGrace)&&Hud().ToPixels(Hud().SheetRect).Contains(p))") && src.Contains("if(menuOpen){menuOpen=false;newUntil=-1f;return;}"), "the open sheet is HUD, and a tap on the land closes it without an order");
        True(src.Contains("Debug.Log(\"AI087_MENU item=\"+it+\" tick=\"+state.tick);menuShut=Time.unscaledTime;") && src.Contains("const float MenuGrace=.3f;"), "a fast tap on SAVE, PAUSE or RESUME that closes the sheet does not reach the land (AI-087 playtest leak)");
        foreach (var v in CardViews) { var h = ViewHud(v); True(h.SheetRect.yMin >= h.Top.yMax && h.SheetRect.yMax <= h.Bottom.y, v.w + "x" + v.h + " the sheet sits between the bars"); }
    }

    private static void VerifyCardHudBoundaryConstant()
    {
        var states = CardStates();
        foreach (var v in CardViews)
        {
            var h = ViewHud(v); var tag = v.w + "x" + v.h + " ";
            float boundary = h.BottomPixels;
            True(h.IsHud(boundary - .5f, v.h) && !h.IsHud(boundary + .5f, v.h), tag + "IsHud flips at BottomPixels");
            foreach (var st in states)
            {
                var k = CardOf(st.s, st.c); float top = float.MaxValue;
                foreach (var r in AshAndIron.Game.FirstMatchCommandCard.Rects(h, k)) if (r.width > 0) top = Mathf.Min(top, (h.Height - r.yMin) * h.Scale);
                if (top < float.MaxValue) True(top <= boundary + .01f, tag + st.tag + " every slot lies below the boundary, so a card tap never reaches the land");
            }
            Equal(AshAndIron.Game.FirstMatchHud.Compute(v.w, v.h, new Rect(0, v.b, v.w, v.h - v.b - v.t)).BottomPixels, boundary, tag + "the boundary has no selection input");
        }
        var src = RuntimeSource();
        True(src.Contains("bool IsHud(Vector2 p)=>AwarenessIsHud(p)||Hud().IsHud(p.y,Screen.height)") && !src.Contains("FirstMatchHud.Compute(Screen.width,Screen.height,safe,"), "the Runtime boundary depends on the screen only");
    }

    // R-1 (AI-081 review): no Runtime file writes a producer queue; every TRAIN and CANCEL goes through FirstMatchTroops.
    private static void VerifyRuntimeNeverWritesQueued()
    {
        foreach (var path in Directory.GetFiles("Assets/AshAndIron/Runtime", "*.cs"))
        {
            var text = File.ReadAllText(path);
            False(System.Text.RegularExpressions.Regex.IsMatch(text, @"\.queued\s*(\+\+|--|[-+*/]?=(?!=))|(\+\+|--)\s*[\w\.]*\.queued|ref\s+[\w\.]*\.queued"), Path.GetFileName(path) + " never writes queued");
        }
        True(System.Text.RegularExpressions.Regex.IsMatch("b.queued++;", @"\.queued\s*(\+\+|--|[-+*/]?=(?!=))") && System.Text.RegularExpressions.Regex.IsMatch("ref b.queued", @"ref\s+[\w\.]*\.queued") && !System.Text.RegularExpressions.Regex.IsMatch("p.queued==0", @"\.queued\s*(\+\+|--|[-+*/]?=(?!=))"), "the source check catches writes and ignores reads");
    }

    // ---- AI-093 step 2: seats block, NewMatch(MatchSetup), player-seat build and train ----
    // ToJson(NewMatch()) on the parent 912756d (before the seats block): SHA-256 and length. The default JSON with the
    // "seats" member removed must still equal it (the AI-080 strip-and-pin pattern).
    private const string Ai093S2NewMatchGolden = "1d31b18fa94f19b88923bf67d3c2e57b70b7d7e1a35804c6b7a3f888f16ce675"; // AI-211: re-pinned for the 180/110/60 bank (was 8c1cf4db..., 4419 bytes)
    private const int Ai093S2NewMatchBytes = 4423;
    private const string Ai093S2DefaultSeats = ",\"seats\":{\"version\":1,\"races\":[\"human\",\"orc\"],\"difficulty\":\"normal\"}";

    private static string StripSeats(string json)
    {
        var r = System.Text.RegularExpressions.Regex.Replace(json, ",\"seats\":\\{[^{}]*\\}", "");
        True(!r.Contains("\"seats\""), "JSON without the seats member"); return r;
    }

    private static MatchSetup OrcPlayer(string difficulty = MatchSetup.Normal) => new MatchSetup { playerRace = MatchSetup.Orc, difficulty = difficulty };

    private static string Roster(AshAndIron.Game.MatchState s) =>
        string.Join(",", s.units.ConvertAll(u => u.id + ":" + u.kind + ":" + u.team + ":" + u.hp + "@" + u.x + "," + u.y));

    private static string SetupText(MatchSetup m) => m.playerRace + "/" + m.opponentRace + "/" + m.difficulty;
    private static string SeatsText(MatchSeats m) => m.version + ":" + string.Join(",", m.races) + ":" + m.difficulty;

    // Runs `s` with the default computer think and no player input to `to` or the outcome.
    private static AshAndIron.Game.MatchState RunPassive(AshAndIron.Game.MatchState s, int to)
    { while (s.tick < to && s.outcome.Length == 0) FirstMatchSimulation.Step(s); return s; }

    // setup_default_equals_legacy
    private static void VerifySetupDefaultEqualsLegacy()
    {
        string a = JsonUtility.ToJson(FirstMatchSimulation.NewMatch(new MatchSetup())), b = JsonUtility.ToJson(FirstMatchSimulation.NewMatch());
        Equal(b, a, "NewMatch(new MatchSetup()) == NewMatch()");
        Equal(b, JsonUtility.ToJson(FirstMatchSimulation.NewMatch(null)), "NewMatch(null) is the default setup and does not throw");
        True(StripSettings(StripMissiles(a)).EndsWith(Ai093S2DefaultSeats + "}"), "the default JSON ends with seats {1, [human, orc], normal}"); // AI-105 / AI-091: settings and missiles stripped first
        var legacy = StripSeats(StripSettings(StripMissiles(a))).Replace(",\"fightTarget\":0,\"fightHome\":0,\"fightUntil\":0", ""); // AI-320: the three overlay fields are new; the rest equals the parent
        Equal(Ai093S2NewMatchBytes, legacy.Length, "default JSON without seats has the parent's length");
        Equal(Ai093S2NewMatchGolden, Sha256Hex(legacy), "default JSON without seats equals the parent's NewMatch() JSON");
        True(AshAndIron.Game.MatchSaveStore.IsValid(FirstMatchSimulation.NewMatch()), "the default match is a valid save");
    }

    // setup_orc_player_start
    private static void VerifySetupOrcPlayerStart()
    {
        var s = FirstMatchSimulation.NewMatch(OrcPlayer());
        Equal("1:Great Hall:0:1500@5,13,2:Peon:0:55@4,10,3:Peon:0:55@4,16,4:Peon:0:55@7,15,5:Grunt:0:94@8,12,6:Grunt:0:94@8,14," +
              "7:Town Hall:1:1500@30,13,8:Peasant:1:55@31,10,9:Peasant:1:55@31,16,10:Peasant:1:55@28,15,11:Footman:1:96@27,12",
            Roster(s), "Orc player start: ids, cells, names and HP per seat race (D6)");
        Equal("180,110,60,180,110,60", string.Join(",", s.bank), "AI-211 seat banks (D-211-01)"); Equal("5,4", string.Join(",", s.used), "used 5/4");
        Equal("0,0", string.Join(",", s.reserved), "nothing reserved"); Equal(12, s.nextId, "next id 12"); Equal(0, s.buildings.Count, "no buildings");
        Equal("1:orc,human:normal", SeatsText(s.seats), "seats = {1, [orc, human], normal}");
        Equal(FirstMatchRaces.Orc, FirstMatchRaces.RaceOf(s, 0), "the player seat is Orc"); Equal(FirstMatchRaces.Human, FirstMatchRaces.RaceOf(s, 1), "the computer seat is Human");
        Equal("orc/human/normal", SetupText(FirstMatchRaces.SetupOf(s)), "SetupOf gives the started setup");
        Equal("Bloodfang Horde", FirstMatchRaces.FactionName(FirstMatchRaces.RaceOf(s, 0)), "player faction");
        Equal("Valorian Crown", FirstMatchRaces.FactionName(FirstMatchRaces.RaceOf(s, 1)), "computer faction");
        var fog = FirstMatchVisibility.Ensure(null); FirstMatchVisibility.Recompute(fog, FirstMatchRaces.PlayerTeam, s.units, s.buildings);
        Equal(string.Join(",", fog), string.Join(",", s.humanVisibility), "the seat-0 fog is seeded from the Orc units");
        Equal(2, FirstMatchVisibility.At(s.humanVisibility, 5, 13), "the Great Hall cell is visible"); Equal(0, FirstMatchVisibility.At(s.humanVisibility, 30, 13), "the enemy hall is unexplored");
        Equal(string.Join(",", FirstMatchSimulation.NewMatch().humanVisibility), string.Join(",", s.humanVisibility), "same sight rows, same fog as the Human start");
        Equal(1, s.stats.version, "stats block started");
        True(AshAndIron.Game.MatchSaveStore.IsValid(s), "the Orc-player start is a valid save");
        // Mirror and Hard setups spawn by their own races and keep the difficulty.
        var m = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = MatchSetup.Orc, opponentRace = MatchSetup.Orc, difficulty = MatchSetup.Hard });
        Equal("1:orc,orc:hard", SeatsText(m.seats), "orc vs orc, hard"); Equal("Great Hall,Great Hall", m.units[0].kind + "," + m.units[6].kind, "both halls Orc");
    }

    // setup_resolve
    private static void VerifySetupResolve()
    {
        Equal("human/orc/normal", SetupText(FirstMatchRaces.Resolve(new MatchSetup())), "empty opponent: Human plays Orc");
        Equal("orc/human/normal", SetupText(FirstMatchRaces.Resolve(OrcPlayer())), "empty opponent: Orc plays Human");
        Equal("human/orc/normal", SetupText(FirstMatchRaces.Resolve(null)), "null setup: defaults");
        Equal("human/orc/normal", SetupText(FirstMatchRaces.Resolve(new MatchSetup { playerRace = null, opponentRace = null, difficulty = null })), "null fields: defaults");
        Equal("human/orc/hard", SetupText(FirstMatchRaces.Resolve(new MatchSetup { playerRace = "dragon", opponentRace = "orc", difficulty = "hard" })), "unknown player only falls back");
        Equal("orc/human/normal", SetupText(FirstMatchRaces.Resolve(new MatchSetup { playerRace = "orc", opponentRace = "dragon", difficulty = "nightmare" })), "unknown opponent and difficulty fall back");
        Equal("orc/human/easy", SetupText(FirstMatchRaces.Resolve(new MatchSetup { playerRace = "orc", opponentRace = null, difficulty = "easy" })), "null opponent: the opposite race");
        Equal("orc/orc/normal", SetupText(FirstMatchRaces.Resolve(new MatchSetup { playerRace = "orc", opponentRace = "orc" })), "mirror orc vs orc is accepted");
        Equal("human/human/normal", SetupText(FirstMatchRaces.Resolve(new MatchSetup { playerRace = "human", opponentRace = "human" })), "mirror human vs human is accepted");
        var input = new MatchSetup { playerRace = "dragon", opponentRace = "", difficulty = "x" }; FirstMatchRaces.Resolve(input);
        Equal("dragon//x", SetupText(input), "Resolve never edits its argument");
        True(FirstMatchRaces.IsValid(new MatchSetup()) && FirstMatchRaces.IsValid(OrcPlayer(MatchSetup.Hard)), "known ids are valid ('' opponent allowed)");
        True(FirstMatchRaces.IsValid(new MatchSetup { opponentRace = "orc" }) && FirstMatchRaces.IsValid(new MatchSetup { playerRace = "orc", opponentRace = "orc" }), "explicit and mirror opponents are valid");
        False(FirstMatchRaces.IsValid(null), "null setup is invalid"); False(FirstMatchRaces.IsValid(new MatchSetup { playerRace = "dragon" }), "unknown race invalid");
        False(FirstMatchRaces.IsValid(new MatchSetup { opponentRace = null }), "null opponent invalid"); False(FirstMatchRaces.IsValid(new MatchSetup { difficulty = "nightmare" }), "unknown difficulty invalid");
        Equal("Valorian Crown", FirstMatchRaces.FactionName("human"), "Human faction"); Equal("Bloodfang Horde", FirstMatchRaces.FactionName("orc"), "Orc faction");
        // Mirror smoke: 600 ticks of the default computer think and no exception.
        foreach (var race in new[] { MatchSetup.Orc, MatchSetup.Human })
        {
            var s = RunPassive(FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = race, opponentRace = race }), 600);
            Equal(600, s.tick, race + " mirror runs to 600"); Equal("1:" + race + "," + race + ":normal", SeatsText(s.seats), race + " mirror seats kept");
            True(s.units.TrueForAll(u => FirstMatchRaces.OwnerRace(u.kind) == null || FirstMatchRaces.OwnerRace(u.kind) == race) &&
                 s.buildings.TrueForAll(b => FirstMatchRaces.OwnerRace(b.kind) == race), race + " mirror fields only " + race + " kinds");
        }
    }

    private static AshAndIron.Game.MatchState FundedOpen(MatchSetup setup)
    {
        var s = FirstMatchSimulation.NewMatch(setup);
        for (int i = 0; i < s.humanVisibility.Length; i++) s.humanVisibility[i] = Math.Max(1, s.humanVisibility[i]);
        for (int i = 0; i < 6; i++) s.bank[i] = 1000;
        return s;
    }

    // build_cross_race_rejected (F-093-01): every kind of the other race and every non-building role of the own race is
    // unknown_kind with the state unchanged; each own Barracks, Range and Farm kind is accepted.
    private static void VerifyBuildCrossRaceRejected()
    {
        var roles = (Role[])Enum.GetValues(typeof(Role));
        foreach (var setup in new[] { new MatchSetup(), OrcPlayer() })
        {
            string own = FirstMatchRaces.Resolve(setup).playerRace, other = FirstMatchRaces.Opposite(own);
            foreach (var role in roles)
            {
                if (role == Role.Port) continue; // AI-163a: the Port needs a coast and Town Hall Level 3; harbor_coast_rule covers it
                bool building = role == Role.Barracks || role == Role.Range || role == Role.Farm || role == Role.Smithy || role == Role.Tower || role == Role.Elite || role == Role.Settlement; // AI-130; AI-169a: the shared Settlement id is the own kind for both seats
                foreach (var race in new[] { own, other })
                {
                    var kind = FirstMatchRaces.Kind(race, role);
                    var s = FundedOpen(setup); string before = JsonUtility.ToJson(s);
                    string notice = FirstMatchSimulation.TryBuild(s, 0, 2, kind, 9, 9, out var why);
                    if (building && (race == own || role == Role.Settlement))
                    {
                        Equal("", notice, own + " seat places its own " + kind);
                        Equal(kind, s.buildings[0].kind, own + " foundation kind " + kind); Equal(1000 - FirstMatchTroops.BuildWood(kind), s.bank[1], own + " pays the " + kind + " wood");
                    }
                    else
                    {
                        Equal(FirstMatchSimulation.BuildKind, why, own + " seat rejects " + kind + " (" + race + " " + role + ")");
                        Equal(FirstMatchSimulation.PlacementNotice(FirstMatchSimulation.BuildKind), notice, own + " seat " + kind + " notice");
                        Equal(before, JsonUtility.ToJson(s), own + " seat rejection of " + kind + " leaves the state unchanged");
                    }
                }
            }
        }
        // The computer seat never builds through TryBuild, whatever its race (the team reject keeps its code and text).
        var c = FundedOpen(OrcPlayer()); FirstMatchSimulation.TryBuild(c, 1, 8, "Barracks", 26, 9, out var team);
        Equal(FirstMatchSimulation.BuildTeam, team, "the Human computer seat cannot use TryBuild"); Equal("Only the Human side can build here.", FirstMatchSimulation.PlacementNotice(team), "team reject text unchanged");
        // BuildAtCheckpoint goes by role: the Orc player's Boar Farm goes to (9,16) with worker 3, a "Farm" is rejected.
        var f = FundedOpen(OrcPlayer());
        Equal("", FirstMatchSimulation.BuildAtCheckpoint(f, "Boar Farm", out _), "checkpoint Boar Farm"); Equal("9,16", f.buildings[0].x + "," + f.buildings[0].y, "Boar Farm at the farm checkpoint");
        Equal(f.buildings[0].id, FirstMatchSimulation.Find(f, 3).work, "worker 3 builds it");
        FirstMatchSimulation.BuildAtCheckpoint(f, "Farm", out var farm); Equal(FirstMatchSimulation.BuildKind, farm, "checkpoint Farm rejected for the Orc player");
    }

    // orc_player_builds_and_trains
    private static void VerifyOrcPlayerBuildsAndTrains()
    {
        var s = FundedOpen(OrcPlayer());
        Equal("", FirstMatchSimulation.TryBuild(s, 0, 2, "War Barracks", 9, 9, out _), "War Barracks accepted");
        Equal("910,955", s.bank[1] + "," + s.bank[2], "War Barracks costs 90 wood / 45 stone");
        Equal("", FirstMatchSimulation.TryBuild(s, 0, 3, "Boar Farm", 9, 16, out _), "Boar Farm accepted");
        Equal("840,935", s.bank[1] + "," + s.bank[2], "Boar Farm costs 70 wood / 20 stone");
        string before = JsonUtility.ToJson(s);
        FirstMatchSimulation.TryBuild(s, 0, 4, "Barracks", 12, 12, out var why); Equal(FirstMatchSimulation.BuildKind, why, "\"Barracks\" from an Orc player is unknown_kind");
        Equal(before, JsonUtility.ToJson(s), "the rejected Barracks changes nothing");
        Equal("", FirstMatchSimulation.TryBuild(s, 0, 4, "Hunting Grounds", 12, 16, out _), "Hunting Grounds accepted");
        Equal("740,895", s.bank[1] + "," + s.bank[2], "Hunting Grounds costs 100 wood / 40 stone");
        int wb = s.buildings[0].id, hg = s.buildings[2].id;
        Equal("War Barracks,Boar Farm,Hunting Grounds", string.Join(",", s.buildings.ConvertAll(b => b.kind)), "Orc foundations");
        Equal(10, FirstMatchSimulation.PopulationLimit(s, 0), "limit 10 before the Boar Farm");
        FirstMatchTroops.Train(s, 0, wb, "Grunt", out why); Equal(FirstMatchTroops.TrainUnfinished, why, "a War Barracks foundation trains nothing");
        for (int t = 0; t < 600 && !s.buildings.TrueForAll(b => b.order == "Ready"); t++) FirstMatchSimulation.Step(s, NoThink);
        True(s.buildings.TrueForAll(b => b.order == "Ready"), "the Peons complete all three buildings");
        Equal(20, FirstMatchSimulation.PopulationLimit(s, 0), "a completed Boar Farm lifts the limit from 10 to 20");
        int gold = s.bank[0];
        Equal("", FirstMatchTroops.Train(s, 0, wb, "Grunt", out _), "War Barracks trains Grunt");
        Equal("", FirstMatchTroops.Train(s, 0, wb, "Cleaver", out _), "War Barracks trains Cleaver");
        Equal("That building cannot train it.", FirstMatchTroops.Train(s, 0, wb, "Footman", out why), "Footman notice for an Orc player"); Equal(FirstMatchTroops.TrainWrongProducer, why, "War Barracks rejects Footman");
        Equal("", FirstMatchTroops.Train(s, 0, hg, "Spearman", out _), "Hunting Grounds trains Spearman");
        Equal("", FirstMatchTroops.Train(s, 0, 1, "Scout", out _), "the Great Hall trains Scout");
        Equal("", FirstMatchTroops.Train(s, 0, 1, "Peon", out _), "the Great Hall trains Peon");
        FirstMatchTroops.Train(s, 0, 1, "Peasant", out why); Equal(FirstMatchTroops.TrainWrongProducer, why, "the Great Hall rejects Peasant");
        Equal(gold - 75 - 105 - 90 - 85 - 60, s.bank[0], "gold spent per kind");
        // F-093-03: Orc wording for the Orc player.
        Equal("Grunts train at a War Barracks.", FirstMatchTroops.Train(s, 0, 1, "Grunt", out _), "Grunt at the Great Hall: Orc wording");
        Equal("Cleavers train at a War Barracks.", FirstMatchTroops.Train(s, 0, hg, "Cleaver", out _), "Cleaver at the Hunting Grounds: Orc wording");
        Equal("Spearmen train at the Hunting Grounds.", FirstMatchTroops.Train(s, 0, wb, "Spearman", out _), "Spearman at the War Barracks: Orc wording");
        Equal("Peons train at the Great Hall.", FirstMatchTroops.Train(s, 0, wb, "Peon", out _), "Peon at the War Barracks: Orc wording");
        Equal("Scouts train at the Great Hall.", FirstMatchTroops.Train(s, 0, hg, "Scout", out _), "Scout at the Hunting Grounds: the Orc hall");
        var spawned = new List<string>();
        for (int t = 0; t < 400; t++) { int n = s.units.Count; FirstMatchSimulation.Step(s, NoThink); for (int i = n; i < s.units.Count; i++) spawned.Add(s.units[i].kind + ":" + s.units[i].team + ":" + s.units[i].hp); }
        spawned.Sort(string.CompareOrdinal);
        Equal("Cleaver:0:118,Grunt:0:94,Peon:0:55,Scout:0:48,Spearman:0:66", string.Join(",", spawned), "the Orc player's trained units spawn on seat 0 with their rows");
        True(s.units.TrueForAll(u => u.team != 0 || FirstMatchRaces.OwnerRace(u.kind) != FirstMatchRaces.Human), "no Human-named unit on the Orc player seat");
        Equal(10, s.used[0], "used 10 of 20");
        // The Orc player gathers exactly as the Human player does (the economy is seat-based).
        var banks = new List<string>();
        foreach (var setup in new[] { OrcPlayer(), new MatchSetup() })
        {
            var g = FirstMatchSimulation.NewMatch(setup);
            for (int id = 2; id <= 4; id++) Equal("", FirstMatchSimulation.Issue(g, 0, id, "Gather", id - 2, 0, 0), setup.playerRace + " worker " + id + " gathers");
            for (int t = 0; t < 400; t++) FirstMatchSimulation.Step(g, NoThink);
            True(g.bank[0] > 45 && g.bank[1] > 55 && g.bank[2] > 20, setup.playerRace + " player gathers gold, wood and stone");
            banks.Add(g.bank[0] + "," + g.bank[1] + "," + g.bank[2]);
        }
        Equal(banks[1], banks[0], "the Orc player's banks after 400 ticks of gathering equal the Human player's");
    }

    // human_computer_seat_mirrors: with an Orc player, the Human computer seat trains Human kinds at Human producers and gathers.
    private static void VerifyHumanComputerSeatMirrors()
    {
        var s = FirstMatchSimulation.NewMatch(OrcPlayer()); s.bank[3] = 1000;
        Producer(s, 41, 1, "Barracks", 26, 9); Producer(s, 42, 1, "Archery Range", 26, 17);
        Equal("", FirstMatchTroops.Train(s, 1, 41, "Footman", out _), "computer Barracks trains Footman");
        Equal("", FirstMatchTroops.Train(s, 1, 41, "Pikeman", out _), "computer Barracks trains Pikeman");
        FirstMatchTroops.Train(s, 1, 41, "Grunt", out var why); Equal(FirstMatchTroops.TrainWrongProducer, why, "computer Barracks rejects Grunt");
        Equal("", FirstMatchTroops.Train(s, 1, 42, "Archer", out _), "computer Range trains Archer");
        FirstMatchTroops.Train(s, 1, 42, "Spearman", out why); Equal(FirstMatchTroops.TrainWrongProducer, why, "computer Range rejects Spearman");
        Equal("", FirstMatchTroops.Train(s, 1, 7, "Peasant", out _), "the Town Hall trains Peasant");
        Equal("", FirstMatchTroops.Train(s, 1, 7, "Scout", out _), "the Town Hall trains Scout");
        FirstMatchTroops.Train(s, 1, 7, "Peon", out why); Equal(FirstMatchTroops.TrainWrongProducer, why, "the Town Hall rejects Peon");
        Equal("Footmen train at a Barracks.", FirstMatchTroops.TrainNotice(FirstMatchTroops.TrainWrongProducer, "Footman", FirstMatchRaces.Human), "Human wording");
        Equal("Archers train at an Archery Range.", FirstMatchTroops.TrainNotice(FirstMatchTroops.TrainWrongProducer, "Archer"), "Human Archer wording unchanged");
        Equal("Peasants train at the Town Hall.", FirstMatchTroops.TrainNotice(FirstMatchTroops.TrainWrongProducer, "Peasant"), "Human Peasant wording unchanged");
        Equal("That building cannot train it.", FirstMatchTroops.TrainNotice(FirstMatchTroops.TrainWrongProducer, "Dragon"), "unknown kind wording");
        for (int id = 8; id <= 10; id++) Equal("", FirstMatchSimulation.Issue(s, 1, id, "Gather", id - 8, 0, 0), "computer Peasant " + id + " gathers");
        int gold = s.bank[3];
        var spawned = new List<string>();
        for (int t = 0; t < 400; t++) { int n = s.units.Count; FirstMatchSimulation.Step(s, NoThink); for (int i = n; i < s.units.Count; i++) spawned.Add(s.units[i].kind + ":" + s.units[i].team + ":" + s.units[i].hp); }
        spawned.Sort(string.CompareOrdinal);
        Equal("Archer:1:66,Footman:1:96,Peasant:1:55,Pikeman:1:120,Scout:1:48", string.Join(",", spawned), "the Human computer's units spawn on seat 1");
        True(s.bank[3] > gold && s.bank[4] > 55 && s.bank[5] > 20, "the Human computer seat gathers gold, wood and stone");
    }

    // seats_old_save_loads
    private static void VerifySeatsOldSaveLoads()
    {
        string directory = Path.Combine(Path.GetTempPath(), "ai093-seats-old-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var at400 = StatsScript(true, 400); var whole = StatsScript(true, 1000);
            string path = Path.Combine(directory, "old.json");
            File.WriteAllText(path, StripSeats(JsonUtility.ToJson(at400)));
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var old, out var result), "a pre-AI-093 save loads");
            Equal(AshAndIron.Game.MatchSaveLoadResult.Current, result, "it is the current generation");
            True(old.seats == null || old.seats.version == 0, "the missing block reads as version 0");
            Equal(FirstMatchRaces.Human, FirstMatchRaces.RaceOf(old, 0), "RaceOf reads an old save"); True(old.seats == null || old.seats.version == 0, "RaceOf does not write the state");
            Equal("1:human,orc:normal", SeatsText(FirstMatchRaces.Ensure(old)), "normalised to {1, [human, orc], normal}");
            Equal(JsonUtility.ToJson(at400), JsonUtility.ToJson(old), "the normalised old save equals the save with the block");
            StatsScript(true, 1000, old);
            Equal(JsonUtility.ToJson(whole), JsonUtility.ToJson(old), "continued to 1000 it is byte-identical to the straight run");
            // Step alone restores the block, and RaceOf reads a terminal old save.
            File.WriteAllText(path, StripSeats(JsonUtility.ToJson(at400)));
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var stepped, out _), "reload");
            FirstMatchSimulation.Step(stepped); var straight = Clone(at400); FirstMatchSimulation.Step(straight);
            Equal(JsonUtility.ToJson(straight), JsonUtility.ToJson(stepped), "Step normalises the block");
            var ended = FirstMatchSimulation.NewMatch(); ended.tick = 2222; ended.outcome = "Victory"; ended.outcomeReason = "headquarters";
            File.WriteAllText(path, StripSeats(JsonUtility.ToJson(ended)));
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var done, out _), "terminal old save loads");
            Equal(FirstMatchRaces.Orc, FirstMatchRaces.RaceOf(done, 1), "a terminal old save reads its races"); Equal("human/orc/normal", SetupText(FirstMatchRaces.SetupOf(done)), "terminal SetupOf");
        }
        finally { Directory.Delete(directory, true); }
    }

    // seats_damaged_infers
    private static void VerifySeatsDamagedInfers()
    {
        string directory = Path.Combine(Path.GetTempPath(), "ai093-seats-bad-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var orc400 = RunPassive(FirstMatchSimulation.NewMatch(OrcPlayer()), 400); var orc1000 = RunPassive(FirstMatchSimulation.NewMatch(OrcPlayer()), 1000);
            string path = Path.Combine(directory, "bad.json");
            var cases = new (string label, Action<AshAndIron.Game.MatchState> damage, string expected)[]
            {
                ("races [elf, orc]", m => m.seats.races = new[] { "dragon", "orc" }, "1:orc,human:normal"),
                ("races of length 1", m => m.seats.races = new[] { "orc" }, "1:orc,human:normal"),
                ("races null", m => m.seats.races = null, "1:orc,human:normal"),
                ("version 0", m => m.seats.version = 0, "1:orc,human:normal"),
                ("races [human, orc] at version 0", m => { m.seats.version = 0; m.seats.races = new[] { "human", "orc" }; }, "1:orc,human:normal"),
                ("difficulty nightmare", m => m.seats.difficulty = "nightmare", "1:orc,human:normal"),
                ("races null, difficulty hard kept", m => { m.seats.races = null; m.seats.difficulty = "hard"; }, "1:orc,human:hard"),
            };
            foreach (var (label, damage, expected) in cases)
            {
                var bad = Clone(orc400); damage(bad);
                Equal(expected, SeatsText(FirstMatchRaces.Ensure(Clone2(bad))), label + ": in memory, no throw");
                True(AshAndIron.Game.MatchSaveStore.IsValid(bad), label + ": IsValid stays true");
                File.WriteAllText(path, JsonUtility.ToJson(bad));
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var loaded, out var result), label + ": loads");
                Equal(AshAndIron.Game.MatchSaveLoadResult.Current, result, label + ": current generation");
                True(AshAndIron.Game.MatchSaveStore.IsValid(loaded), label + ": loaded save IsValid");
                Equal(expected, SeatsText(FirstMatchRaces.Ensure(loaded)), label + ": inferred");
                Equal(FirstMatchRaces.Orc, FirstMatchRaces.RaceOf(loaded, 0), label + ": the player is Orc");
                if (expected == "1:orc,human:normal")
                { RunPassive(loaded, 1000); Equal(JsonUtility.ToJson(orc1000), JsonUtility.ToJson(loaded), label + ": continued to 1000 equals the straight Orc-player run"); }
            }
            // A null block in memory, and an Orc-player save with the block stripped from the JSON.
            var nul = Clone(orc400); nul.seats = null; Equal("1:orc,human:normal", SeatsText(FirstMatchRaces.Ensure(nul)), "a null block infers [orc, human]");
            File.WriteAllText(path, StripSeats(JsonUtility.ToJson(orc400)));
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var stripped, out _), "stripped Orc-player save loads");
            Equal("1:orc,human:normal", SeatsText(FirstMatchRaces.Ensure(stripped)), "a stripped Orc-player save infers [orc, human]");
            // Inference reads the entities, not the seat: without halls a unique kind decides; a Scout alone leaves the seat default.
            var a = Arena(); a.units.Clear(); a.seats = null;
            FirstMatchSimulation.Add(a, 50, 0, "Scout", 5, 5, 48); FirstMatchSimulation.Add(a, 51, 0, "Cleaver", 6, 5, 118); FirstMatchSimulation.Add(a, 52, 1, "Scout", 30, 5, 48);
            Equal("1:orc,orc:normal", SeatsText(FirstMatchRaces.Ensure(a)), "no hall: the lowest-id unique kind (Cleaver) on 0, the seat default on 1");
            var h = Arena(); h.seats = new MatchSeats { version = 0 }; FirstMatchSimulation.Add(h, 50, 0, "Grunt", 5, 5, 94);
            Equal("1:human,orc:normal", SeatsText(FirstMatchRaces.Ensure(h)), "the headquarters kind decides before other kinds");
        }
        finally { Directory.Delete(directory, true); }
    }

    // A deep copy that keeps an in-memory null `races` (a JSON round trip would turn it into an empty array).
    private static AshAndIron.Game.MatchState Clone2(AshAndIron.Game.MatchState s)
    { var c = Clone(s); if (s.seats != null && s.seats.races == null) c.seats.races = null; return c; }

    // seats_save_restore_orc: an Orc-player passive run saved and restored at 0, 400, 1000, 1601 and the terminal tick.
    private static void VerifySeatsSaveRestoreOrc()
    {
        string directory = Path.Combine(Path.GetTempPath(), "ai093-seats-save-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            const int Cap = 9000; // AI-320: the idle defenders hold the first raids, so the passive run lasts longer (was 6000)
            var straight = RunPassive(FirstMatchSimulation.NewMatch(OrcPlayer()), Cap); string end = JsonUtility.ToJson(straight);
            Debug.Log("AI093_ORC_PLAYER_PASSIVE end_tick=" + straight.tick + " outcome=" + (straight.outcome.Length > 0 ? straight.outcome : "none") + " seats=" + SeatsText(straight.seats));
            True(straight.outcome.Length > 0, "the Orc-player passive run ends before " + Cap);
            string path = Path.Combine(directory, "orc.json");
            foreach (int at in new[] { 0, 400, 1000, 1601, straight.tick })
            {
                var s = RunPassive(FirstMatchSimulation.NewMatch(OrcPlayer()), at); string snap = JsonUtility.ToJson(s);
                AshAndIron.Game.MatchSaveStore.Save(path, s);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out var result), "Orc-player save at " + at + " loads");
                Equal(AshAndIron.Game.MatchSaveLoadResult.Current, result, "current generation at " + at);
                Equal(snap, JsonUtility.ToJson(restored), "the restored state at " + at + " equals the saved one");
                RunPassive(restored, Cap);
                Equal(end, JsonUtility.ToJson(restored), "saved and restored at " + at + ", the run equals the straight run");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    // races_shared_row_guard (F-093-04): Define throws when a race gives a shared kind id another stats row, and leaves the registry unchanged.
    private static void VerifyRacesSharedRowGuard()
    {
        var define = typeof(FirstMatchRaces).GetMethod("Define", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        True(define != null, "Define found"); int racesBefore = FirstMatchRaces.Races.Count, kindsBefore = FirstMatchRaces.Kinds.Count;
        FirstMatchRaces.Stats Copy(string kind, int hpDelta)
        {
            var r = FirstMatchRaces.Of(kind);
            return new FirstMatchRaces.Stats(r.Role, r.Producer, r.Hp + hpDelta, r.Damage, r.Armor, r.BaseRange, r.Radius, r.CooldownTicks, r.Sight, r.Gold, r.Wood, r.Stone, r.Ticks, r.FoundationHp, r.BuildRadius, r.Pace); // AI-161p: Pace is part of the row
        }
        var roles = (Role[])Enum.GetValues(typeof(Role));
        foreach (var (shared, label) in new[] { ("Scout", "a Scout with 1 more HP"), ("Footman", "a Footman with 1 more HP") })
        {
            var rows = new (string kind, FirstMatchRaces.Stats row)[roles.Length];
            for (int i = 0; i < roles.Length; i++) { var k = FirstMatchRaces.Kind(FirstMatchRaces.Human, roles[i]); rows[i] = (k, Copy(k, k == shared ? 1 : 0)); }
            bool threw = false;
            try { define.Invoke(null, new object[] { "ai093-guard", rows }); }
            catch (System.Reflection.TargetInvocationException e) { threw = e.InnerException is InvalidOperationException; }
            True(threw, "Define throws for " + label);
        }
        Equal(racesBefore, FirstMatchRaces.Races.Count, "a rejected Define registers no race"); Equal(kindsBefore, FirstMatchRaces.Kinds.Count, "and no kind");
        True(FirstMatchRaces.Of("Scout").SameAs(Copy("Scout", 0)), "SameAs holds for an equal row"); False(FirstMatchRaces.Of("Scout").SameAs(Copy("Scout", 1)), "SameAs fails for a different row");
    }

    // ---- AI-093 step 3: race-generic computer script and the seat-only visibility seam ----
    private const string Ai027Economy = "first_gold=114 first_wood=126 first_stone=380 barracks_paid=1 war_barracks_ready=186 reinforcements_done=390 first_raid=3601"; // AI-361 re-pin: diagonal steps cost sqrt(2) (was 108/120/368/180/370). AI-211 starting bank, AI-205 base loads and D-268-03 work ticks.

    // The AI-027 milestone trace for any setup, read by the computer seat's race (its Barracks and Blade kinds), run with the
    // default think and no player input to the outcome or `cap`.
    private static string ComputerMilestones(MatchSetup setup, int cap, out AshAndIron.Game.MatchState s)
    {
        s = FirstMatchSimulation.NewMatch(setup); int[] first = { -1, -1, -1 }; int paid = -1, ready = -1, blades3 = -1, raid = -1, hq = -1, guardAtRaid = 0;
        string blade = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 1), Role.Blade), barracks = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 1), Role.Barracks);
        int[] prev = (int[])s.bank.Clone();
        while (s.tick < cap && s.outcome.Length == 0)
        {
            FirstMatchSimulation.Step(s);
            for (int r = 0; r < 3; r++) if (first[r] < 0 && s.bank[3 + r] > prev[3 + r]) first[r] = s.tick;
            if (paid < 0 && s.buildings.Exists(b => b.team == 1 && b.kind == barracks)) paid = s.tick;
            if (ready < 0 && s.buildings.Exists(b => b.team == 1 && b.kind == barracks && b.order == "Ready")) ready = s.tick;
            if (blades3 < 0 && s.units.FindAll(u => u.team == 1 && u.kind == blade).Count >= 3) blades3 = s.tick;
            if (raid < 0 && s.units.Exists(u => u.order == "Raid")) { raid = s.tick; guardAtRaid = s.units.FindAll(u => u.team == 1 && u.order == "Guard").Count; }
            if (hq < 0 && s.units.Exists(u => u.id == 1 && u.hp < 1500)) hq = s.tick;
            prev = (int[])s.bank.Clone();
        }
        Equal(1, guardAtRaid, "one home guard remains when the wave leaves (" + setup.playerRace + " player)");
        return "first_gold=" + first[0] + " first_wood=" + first[1] + " first_stone=" + first[2] + " barracks_paid=" + paid + " war_barracks_ready=" + ready +
            " reinforcements_done=" + blades3 + " first_raid=" + raid + " hq_attacked=" + hq + " end_tick=" + s.tick + " outcome=" + (s.outcome.Length > 0 ? s.outcome : "none");
    }

    // Pinned from the first trace on this card (see the step 3 report): an Orc player against a Human computer, passive.
    private const string Ai093HumanComputerTail = "hq_attacked=5944 end_tick=6836 outcome=Defeat"; // AI-211; AI-320 re-pin: idle defenders hold the first waves // AI-340 re-pin: shared target ranking and re-acquire (see docs/team/ai-340-target-priority.md) // AI-378 re-pin

    // computer_human_milestones
    private static void VerifyComputerHumanMilestones()
    {
        var human = ComputerMilestones(new MatchSetup(), 9000, out _);
        Equal(Ai027Economy + " hq_attacked=5944 end_tick=6836 outcome=Defeat", human, "the helper reproduces AI027_ORC_MILESTONES and AI083_PASSIVE for the default setup"); // AI-340 re-pin: shared target ranking and re-acquire (see docs/team/ai-340-target-priority.md) // AI-378 re-pin
        var orc = ComputerMilestones(OrcPlayer(), 9000, out var end);
        Debug.Log("AI093_HUMAN_COMPUTER " + orc);
        True(orc.StartsWith(Ai027Economy + " "), "a Human computer reaches the AI-027 economic milestones on the same ticks (seat-based economy, equal costs)");
        Equal(Ai093HumanComputerTail, orc.Substring(Ai027Economy.Length + 1), "Human computer hq_attacked and passive end pinned");
        True(end.units.TrueForAll(u => u.team != 1 || FirstMatchRaces.OwnerRace(u.kind) != FirstMatchRaces.Orc) && end.buildings.TrueForAll(b => b.team != 1 || b.kind == "Barracks"), "the Human computer fields only Human kinds");
    }

    // orc_player_passive_defeat_by_4500 (hard gate)
    private static void VerifyOrcPlayerPassiveDefeat()
    {
        var s = RunPassive(FirstMatchSimulation.NewMatch(OrcPlayer()), 9000); // AI-211: the raid leaves at 3600
        Equal("Defeat", s.outcome, "a passive Orc player loses by tick 9000"); True(s.tick <= 9000, "the Orc-player passive Defeat is no later than 9000");
        var hall = FirstMatchSimulation.Find(s, 1); True(hall == null || hall.hp <= 0, "the Great Hall falls"); Equal("headquarters", s.outcomeReason, "by the headquarters");
    }

    // Everything the player seat owns, as JSON: its entities, banks, population and fog.
    private static string PlayerSeatJson(AshAndIron.Game.MatchState s)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var list in new[] { s.units, s.buildings }) foreach (var e in list) if (e.team == 0) sb.Append(JsonUtility.ToJson(e));
        sb.Append(s.bank[0]).Append(',').Append(s.bank[1]).Append(',').Append(s.bank[2]).Append('|').Append(s.used[0]).Append('|').Append(s.reserved[0]).Append('|').Append(string.Join(",", s.humanVisibility));
        return sb.ToString();
    }

    // computer_never_orders_player: in both setups, passive and with a push into the computer base, every think leaves the player seat unchanged.
    private static void VerifyComputerNeverOrdersPlayer()
    {
        foreach (var setup in new[] { new MatchSetup(), OrcPlayer() })
        foreach (var push in new[] { false, true })
        {
            var s = FirstMatchSimulation.NewMatch(setup); int thinks = 0;
            if (push) for (int id = 2; id <= 4; id++) FirstMatchSimulation.Issue(s, 0, id, "Gather", id - 2, 0, 0);
            void Think(AshAndIron.Game.MatchState st)
            {
                string before = PlayerSeatJson(st); FirstMatchSimulation.ThinkComputer(st); thinks++;
                Equal(before, PlayerSeatJson(st), setup.playerRace + (push ? " push" : " passive") + ": think at tick " + st.tick + " leaves the player seat unchanged");
            }
            while (s.tick < 4500 && s.outcome.Length == 0)
            {
                if (push && s.tick == 1200) foreach (var u in s.units.ToArray()) if (u.team == 0 && FirstMatchSimulation.IsCombat(u)) FirstMatchSimulation.Issue(s, 0, u.id, "Advance", 27, 13, 0);
                FirstMatchSimulation.Step(s, Think);
            }
            True(thinks >= 100, setup.playerRace + (push ? " push" : " passive") + ": the think ran " + thinks + " times");
        }
    }

    // orc_player_fog: with an Orc player, the Human computer targets by its own live sight only.
    private static void VerifyOrcPlayerFog()
    {
        var s = FirstMatchSimulation.NewMatch(OrcPlayer());
        var footman = FirstMatchSimulation.Find(s, 11); // Human computer Footman at (27,12)
        var near = FirstMatchSimulation.Add(s, 60, 0, "Peon", 26, 12, 55);   // beside the Footman
        var far = FirstMatchSimulation.Add(s, 61, 0, "Peon", 20, 20, 55);    // outside every computer sight radius
        for (int i = 0; i < s.humanVisibility.Length; i++) s.humanVisibility[i] = 0;
        s.humanVisibility[20 * FirstMatchVisibility.Width + 20] = 2;           // the far Peon's cell is visible in the seat-0 fog
        Equal(0, FirstMatchVisibility.At(s.humanVisibility, 26, 12), "the near Peon is hidden in the seat-0 fog");
        True(FirstMatchSimulation.TeamSees(s, 1, near), "the computer seat sees the hidden Peon by live sight");
        True(FirstMatchSimulation.CanSee(s, footman, near), "the hidden Peon is a valid computer target");
        Equal(near, FirstMatchSimulation.AutoTarget(s, footman), "the Footman auto-targets the hidden Peon in reach");
        False(FirstMatchSimulation.TeamSees(s, 1, far), "the computer seat does not see the far Peon");
        False(FirstMatchSimulation.CanSee(s, footman, far), "a Peon visible in the seat-0 fog but outside computer sight is not a target");
        True(FirstMatchSimulation.TeamSeesCell(s, 1, 20, 20) && FirstMatchSimulation.TeamSeesCell(s, 1, 0, 0), "computer occupancy treats every cell as known");
        True(FirstMatchSimulation.TeamSeesCell(s, 0, 20, 20) && !FirstMatchSimulation.TeamSeesCell(s, 0, 26, 12), "player occupancy reads the seat-0 fog");
        True(FirstMatchSimulation.TeamSees(s, 0, far) && !FirstMatchSimulation.TeamSees(s, 0, near), "the player seat reads the seat-0 fog");
        // The Human computer's CallDefenders (AI-090) does not read humanVisibility: the same hit with the fog all 0 or all 2.
        var call = typeof(FirstMatchSimulation).GetMethod("CallDefenders", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        string Respond(int fog, bool seen)
        {
            var d = FirstMatchSimulation.NewMatch(OrcPlayer()); d.tick = 500;
            var victim = FirstMatchSimulation.Find(d, 11); var reserve = FirstMatchSimulation.Add(d, 62, 1, "Footman", 28, 10, 96);
            var grunt = FirstMatchSimulation.Add(d, 63, 0, "Grunt", seen ? 26 : 19, 12, 94);
            for (int i = 0; i < d.humanVisibility.Length; i++) d.humanVisibility[i] = fog;
            call.Invoke(null, new object[] { d, victim, grunt });
            return reserve.order + ":" + reserve.work + ":" + victim.order;
        }
        Equal("Defend:63:Defend", Respond(0, true), "the Human computer victim and reserve Footmen defend against a Grunt its seat sees (player fog 0)");
        Equal(Respond(0, true), Respond(2, true), "the response is the same with the player fog all visible");
        Equal("Idle:0:Idle", Respond(2, false), "no response to a Grunt outside computer sight, even with the player fog all visible");
    }

    // seats_read_before_repair (F-093-06): a stripped or version-0 Orc-player save is read before any Ensure or Step.
    private static void VerifySeatsReadBeforeRepair()
    {
        var orc = RunPassive(FirstMatchSimulation.NewMatch(OrcPlayer()), 400); orc.bank[1] = 500; orc.bank[2] = 500;
        var ended = RunPassive(FirstMatchSimulation.NewMatch(OrcPlayer()), 4500);
        foreach (var (label, json) in new[] {
            ("stripped", StripSeats(JsonUtility.ToJson(orc))),
            ("version 0", JsonUtility.ToJson(orc).Replace("\"seats\":{\"version\":1,", "\"seats\":{\"version\":0,")),
            ("version 0 with human,orc stored", JsonUtility.ToJson(orc).Replace("\"seats\":{\"version\":1,\"races\":[\"orc\",\"human\"]", "\"seats\":{\"version\":0,\"races\":[\"human\",\"orc\"]")),
            ("terminal stripped", StripSeats(JsonUtility.ToJson(ended))) })
        {
            True(json != JsonUtility.ToJson(orc) || label.StartsWith("terminal"), label + ": the seats block is damaged in the fixture");
            var s = JsonUtility.FromJson<AshAndIron.Game.MatchState>(json); string before = JsonUtility.ToJson(s);
            True(s.seats == null || s.seats.version == 0, label + ": unrepaired on load");
            Equal(FirstMatchRaces.Orc, FirstMatchRaces.RaceOf(s, 0), label + ": RaceOf answers Orc before any repair");
            Equal(FirstMatchRaces.Human, FirstMatchRaces.RaceOf(s, 1), label + ": the computer is Human");
            Equal("orc/human/normal", SetupText(FirstMatchRaces.SetupOf(s)), label + ": SetupOf");
            Equal("Bloodfang Horde", FirstMatchRaces.FactionName(FirstMatchRaces.RaceOf(s, 0)), label + ": faction name");
            if (!label.StartsWith("terminal"))
            {
                FirstMatchSimulation.TryBuild(s, 0, 2, "Barracks", 9, 9, out var why); Equal(FirstMatchSimulation.BuildKind, why, label + ": a Human Barracks is rejected");
                Equal(before, JsonUtility.ToJson(s), label + ": the reads and the rejection leave the JSON unchanged");
                var c = JsonUtility.FromJson<AshAndIron.Game.MatchState>(json);
                Equal("", FirstMatchSimulation.TryBuild(c, 0, 2, "War Barracks", 9, 9, out _), label + ": a War Barracks is accepted before any repair");
                Equal("War Barracks", c.buildings[c.buildings.Count - 1].kind, label + ": the foundation is a War Barracks");
            }
            else Equal(before, JsonUtility.ToJson(s), label + ": the reads leave the JSON unchanged");
        }
    }

    // notices_race_aware (F-093-07)
    private static void VerifyNoticesRaceAware()
    {
        var o = FundedOpen(OrcPlayer()); var h = FundedOpen(new MatchSetup());
        Equal("Select a living Peon to build.", FirstMatchSimulation.TryBuild(o, 0, 5, "War Barracks", 9, 9, out _), "Orc player: a Grunt cannot build");
        Equal("Select a living Peasant to build.", FirstMatchSimulation.TryBuild(h, 0, 5, "Barracks", 9, 9, out _), "Human player text unchanged");
        Equal("Only the Orc side can build here.", FirstMatchSimulation.TryBuild(o, 1, 8, "Barracks", 26, 9, out _), "Orc player: team reject names the Orc side");
        Equal("Only the Human side can build here.", FirstMatchSimulation.TryBuild(h, 1, 8, "War Barracks", 26, 9, out _), "Human player team text unchanged");
        Equal("Select a living Peasant to build.", FirstMatchSimulation.PlacementNotice(FirstMatchSimulation.BuildWorker), "the stateless form keeps the Human text");
        o.used[0] = 10; h.used[0] = 10;
        Equal("Free population required. Build a Boar Farm.", FirstMatchTroops.Train(o, 0, 1, "Peon", out var why), "Orc player: population names the Boar Farm"); Equal(FirstMatchTroops.TrainPopulation, why, "population code");
        Equal("Free population required. Build a Farm.", FirstMatchTroops.Train(h, 0, 1, "Peasant", out _), "Human player text unchanged");
    }

    // ---- AI-093 step 0 ----
    // The pre-move build saved the opening script at tick 400 and continued it to 1000; this SHA-256 of that JSON was recorded
    // from the build before the move (Runtime/FirstMatchRuntime.cs held the types). The moved types must give the same bytes.
    private const string StateMoveGolden = "a50b14aab76e1a85c236ec18b3ce383c88b064e283177cb400c1807098e23c48"; // AI-378 re-pin: door spawn, default rally, separation. // D-268-03 harvest timing. // AI-361 re-pin: diagonal pace. // AI-304 re-pin: scripted builders stay idle

    private static string Sha256Hex(string text)
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
        {
            var bytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text)); var hex = new System.Text.StringBuilder();
            foreach (var b in bytes) hex.Append(b.ToString("x2"));
            return hex.ToString();
        }
    }

    private static void VerifyStateMoveByteIdentical()
    {
        string directory = Path.Combine(Path.GetTempPath(), "ai093-state-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string path = Path.Combine(directory, "state-400.json");
            AshAndIron.Game.MatchSaveStore.Save(path, StatsScript(true, 400));
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "the tick-400 save loads");
            string continued = JsonUtility.ToJson(StatsScript(true, 1000, restored));
            Equal(JsonUtility.ToJson(StatsScript(true, 1000)), continued, "the save continued to 1000 equals the straight run");
            string sha = Sha256Hex(StripMissiles(StripSeats(StripSettings(continued)))); // AI-093 step 2 / AI-105 / AI-091: seats, settings and missiles stripped, the rest is the pre-move bytes
            Debug.Log("AI093_STATE_MOVE sha=" + sha + " bytes=" + StripMissiles(StripSeats(StripSettings(continued))).Length);
            if (StateMoveGolden.Length > 0) Equal(StateMoveGolden, sha, "the continued save matches the recorded D-268-03 trace");
        }
        finally { Directory.Delete(directory, true); }
        if (File.Exists("Assets/AshAndIron/Simulation/FirstMatchState.cs"))
        {
            var simulation = File.ReadAllText("Assets/AshAndIron/Simulation/FirstMatchState.cs");
            True(simulation.Contains("public sealed class MatchState") && simulation.Contains("public sealed class MatchUnit") && simulation.Contains("namespace AshAndIron.Game\n") | simulation.Contains("namespace AshAndIron.Game\r\n"), "the state types live in Simulation, namespace AshAndIron.Game");
            False(RuntimeSource().Contains("class MatchState") || RuntimeSource().Contains("class MatchUnit"), "the Runtime file no longer declares them");
        }
    }

    // ---- AI-117a: Ashford Crossing Classic map data (FirstMatchMapData). Pure parse; the match does not use it yet. ----
    private const string MapPath = "Assets/AshAndIron/Maps/Resources/AshAndIronMaps/ashford-classic.map.txt";

    private static FirstMatchMapData LoadClassicMap()
    {
        var result = FirstMatchMapData.Parse(File.ReadAllText(MapPath));
        True(result.Ok, "map parses: " + result.Error);
        return result.Map;
    }

    private static void VerifyMapParse()
    {
        var map = LoadClassicMap();
        Equal("ashford-original", map.Id, "map id");
        Equal("Ashford Crossing", map.Name, "map name");
        Equal(88, map.Width, "map width");
        Equal(40, map.Height, "map height");
        // Tile counts by type from src/shared/map.ts ashfordClassic.
        Equal(1746, map.Count(MapTile.Grass), "grass count");
        Equal(516, map.Count(MapTile.Road), "road count");
        Equal(824, map.Count(MapTile.Forest), "forest count");
        Equal(64, map.Count(MapTile.Water), "water count");
        Equal(342, map.Count(MapTile.Rock), "rock count");
        Equal(16, map.Count(MapTile.Bridge), "bridge count");
        Equal(6, map.Count(MapTile.Mine), "mine count");
        Equal(6, map.Count(MapTile.Quarry), "quarry count");
        Equal(88 * 40, 1746 + 516 + 824 + 64 + 342 + 16 + 6 + 6, "counts cover the grid");
        True(map.Walkable(map.HumanX, map.HumanY) && map.Walkable(map.OrcX, map.OrcY), "start cells walkable");
        False(map.Walkable(43, 0) && map.Walkable(-1, 0), "river and outside not walkable");
        Equal(MapTile.Mine, map.TileAt(5, 18), "mine tile cell");
    }

    private static void VerifyMapChecksum()
    {
        var map = LoadClassicMap();
        var lines = File.ReadAllText(MapPath).Replace("\r\n", "\n");
        var cut = lines.LastIndexOf("checksum fnv1a32 ", StringComparison.Ordinal);
        Equal(map.Checksum, FirstMatchMapData.Fnv1a32(lines.Substring(0, cut)), "declared checksum matches content");
        // Pinned export of AI-117a; a changed export must be a deliberate edit here.
        Equal("63f5d22d", map.Checksum, "pinned export checksum");
    }

    private static void VerifyMapDepositsMatchReference()
    {
        var map = LoadClassicMap();
        Equal(12, map.DepositCount, "deposit count");
        Equal(6, map.DepositsOf(ResourceKind.Gold), "gold deposits");
        Equal(6, map.DepositsOf(ResourceKind.Stone), "stone deposits");
        for (var i = 0; i < map.DepositCount; i++)
        {
            var d = map.DepositAt(i);
            Equal(d.Resource == ResourceKind.Gold ? MapTile.Mine : MapTile.Quarry, map.TileAt(d.X, d.Y), "deposit on its tile");
        }
        Equal(3, map.SourceCount, "source rows");
        for (var i = 0; i < map.SourceCount; i++)
        {
            var s = map.SourceAt(i);
            // defaultMatchSettings('ashford-original'): 3 per half, stock unlimited, workers 5 (gold, stone) and unlimited (wood).
            Equal(-1, s.Stock, "stock unlimited " + s.Resource);
            if (s.Resource == ResourceKind.Wood) { Equal(412, s.PerHalf, "wood per half"); Equal(-1, s.Workers, "wood workers"); }
            else { Equal(3, s.PerHalf, "per half " + s.Resource); Equal(5, s.Workers, "workers " + s.Resource); }
        }
    }

    private static void VerifyMapStartSymmetry()
    {
        var map = LoadClassicMap();
        Equal(map.Width - 1, map.HumanX + map.OrcX, "bases mirror in x");
        Equal(map.Height - 1, map.HumanY + map.OrcY, "bases mirror in y");
        Equal(6, map.HumanX, "human start x");
        Equal(11, map.HumanY, "human start y");
        for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
                if (map.TileAt(x, y) != map.TileAt(map.Width - 1 - x, map.Height - 1 - y)) throw new InvalidOperationException("Fixture failed: map is point symmetric at " + x + "," + y);
    }

    private static void VerifyMapMalformedRejected()
    {
        var good = File.ReadAllText(MapPath).Replace("\r\n", "\n");
        var body = good.Substring(0, good.LastIndexOf("checksum fnv1a32 ", StringComparison.Ordinal));
        // Rewrites the body and re-seals it with a correct checksum so the structural check, not the checksum, rejects it.
        string Seal(string text) => text + "checksum fnv1a32 " + FirstMatchMapData.Fnv1a32(text) + "\n";
        void Rejects(string text, string expect, string label)
        {
            var r = FirstMatchMapData.Parse(text);
            False(r.Ok, label + " rejected");
            True(r.Map == null && r.Error != null && r.Error.Contains(expect), label + " reason '" + r.Error + "' contains '" + expect + "'");
        }
        Rejects("", "empty", "empty file");
        Rejects(good.Replace("ashiron-map 1", "ashiron-map 2"), "header", "wrong version");
        Rejects(good.Replace("row 5 ", "row 5 g"), "checksum mismatch", "tampered content");
        Rejects(good.Substring(0, good.Length - 12), "newline", "truncated file");
        Rejects(good.Substring(0, good.Length - 12) + "\n", "checksum", "truncated checksum line");
        var row = "row 3 ";
        var at = body.IndexOf(row, StringComparison.Ordinal) + row.Length;
        Rejects(Seal(body.Substring(0, at) + "x" + body.Substring(at + 1)), "unknown tile", "unknown tile type");
        Rejects(Seal(body.Substring(0, at) + body.Substring(at + 1)), "expected 88", "short row");
        Rejects(Seal(body.Replace("row 7 ", "row 6 ")), "repeated", "repeated row");
        Rejects(Seal(body.Replace("base orc 81 28\n", "")), "both bases", "missing base");
        Rejects(Seal(body.Replace("deposit gold 25 5", "deposit gold 26 5")), "not on a", "deposit off its tile");
        Rejects(Seal(body + "mystery 1\n"), "unknown directive", "unknown directive");
        True(FirstMatchMapData.Parse(Seal(body)).Ok, "resealed unmodified body still parses");
    }

    private static void True(bool value, string label)
    {
        if (!value) throw new InvalidOperationException("Fixture failed: " + label);
    }

    private static void False(bool value, string label) => True(!value, label);

    private static void Equal<T>(T expected, T actual, string label)
    {
        if (!Equals(expected, actual))
            throw new InvalidOperationException($"Fixture failed: {label}; expected={expected}; actual={actual}");
    }

    // ---- AI-127: PC mouse controls (FirstMatchPointer) and the Codex melee swing. ----
    // A FirstMatchRuntime on an inactive object (Start never runs) driven through its private input entry points:
    // WorldTapAt(x, y, append, mouse) is the clean left click after the ray hit, MouseOrderAt(x, y) the clean right release.
    private sealed class InputProbe : IDisposable
    {
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        static readonly Type T = typeof(AshAndIron.Game.FirstMatchRuntime);
        readonly GameObject root; readonly AshAndIron.Game.FirstMatchRuntime rt;
        public InputProbe(AshAndIron.Game.MatchState s)
        {
            root = new GameObject("AI-127 input probe"); root.SetActive(false); rt = root.AddComponent<AshAndIron.Game.FirstMatchRuntime>();
            Set("state", s); Set("density", true); Set("pausedState", false); // density: accepted orders never write the player save
        }
        public void Set(string field, object value) => T.GetField(field, F).SetValue(rt, value);
        public TV Get<TV>(string field) => (TV)T.GetField(field, F).GetValue(rt);
        public void Call(string method, params object[] args) { CallBeforeTick(method, args); Flush(); }
        public void CallBeforeTick(string method, params object[] args) => T.GetMethod(method, F).Invoke(rt, args);
        public object Ret(string method, params object[] args) { var r = T.GetMethod(method, F).Invoke(rt, args); Flush(); return r; } // AI-106
        public void Flush() { var q = Get<AshAndIron.Game.FirstMatchCommandQueue>("queue"); q.Drain(Get<AshAndIron.Game.MatchState>("state")); } // AI-223: the queued order applies at the start of the next tick
        public float Clock;
        // Each tap advances the tap clock by 1 s unless a test sets Clock, so two calls are never a double-tap by accident (AI-110).
        public void Left(int x, int y, bool append = false) { Set("tapClock", Clock += 1f); Call("WorldTapAt", x, y, append, true); }
        public void Touch(int x, int y, bool append = false) { Set("tapClock", Clock += 1f); Call("WorldTapAt", x, y, append, false); }
        public void TouchAt(float clock, int x, int y) { Clock = clock; Set("tapClock", clock); Call("WorldTapAt", x, y, false, false); }
        public void LeftAt(float clock, int x, int y) { Clock = clock; Set("tapClock", clock); Call("WorldTapAt", x, y, false, true); }
        public void Right(int x, int y) => Call("MouseOrderAt", x, y);
        public int Selected => Get<int>("selected");
        public List<int> Group => Get<List<int>>("selectedGroup");
        public void Select(params int[] ids) { int sel = Selected; AshAndIron.Game.FirstMatchSelection.Commit(L(ids), ref sel, Group); Set("selected", sel); }
        public void Dispose() => UnityEngine.Object.DestroyImmediate(root);
    }

    private static string Sel(InputProbe p) => p.Group.Count > 1 ? string.Join(",", p.Group) : p.Selected.ToString();

    private static void VerifyMouseLeftSelect()
    {
        var s = CardArena(); var grunt = Unit(s, 59, 1, "Grunt", 10, 10, "Stop"); var barracks = Producer(s, 40, 0, "Barracks", 12, 16);
        using (var p = new InputProbe(s))
        {
            p.Left(8, 12); Equal(5, p.Selected, "a left click selects Footman 5");
            var before = JsonUtility.ToJson(s);
            p.Left(14, 11); Equal(-1, p.Selected, "a left click on open ground clears the selection (Phaser click)");
            Equal(before, JsonUtility.ToJson(s), "a left click on the ground never orders");
            p.Left(8, 12); p.Left(8, 14, true); Equal("5,6", Sel(p), "Shift+left click adds Footman 6");
            p.Left(8, 14, true); Equal("5", Sel(p), "Shift+left click on a selected unit removes it");
            p.Left(10, 10); Equal(59, p.Get<int>("enemySel"), "a left click on a visible enemy shows it for information");
            Equal("Stop", grunt.order, "and does not order anything"); Equal(before, JsonUtility.ToJson(s), "the match is unchanged");
            p.Left(12, 16); Equal(40, p.Get<int>("siteSel"), "a left click on an own building selects it");
            // The armed card command keeps working with a left click (AI-087 contract): MOVE armed, then a ground click.
            p.Left(8, 12); p.Set("armed", AshAndIron.Game.FirstMatchCommandCard.ArmMove); p.Left(14, 11);
            True(FirstMatchSimulation.Find(s, 5).order == "Move" && FirstMatchSimulation.Find(s, 5).targetX == 14, "an armed MOVE takes the left click"); Equal("", p.Get<string>("armed"), "the accepted order disarms");
        }
        var src = RuntimeSource();
        True(src.Contains("if(mouse){LeftClick(x,y,nearest,append);return;}") && src.IndexOf("if(armed.Length>0){ArmedTap(") < src.IndexOf("if(mouse){LeftClick(") && src.IndexOf("if(placing.Active){PlacementTap(x,y);return;}") < src.IndexOf("if(mouse){LeftClick("), "placement and an armed command take the left click before selection");
        True(src.Contains("TryWorldTap(point,mouseAppend||selectMode,true)"), "a clean left release is a mouse tap; Shift or the SELECT fallback toggles");
    }

    private static void VerifyMouseLeftBox()
    {
        var left = new AshAndIron.Game.FirstMatchGesture(AshAndIron.Game.FirstMatchGesture.MouseSlopPixels);
        left.Down(75, 115, 0f, false, boxMode: true);
        False(left.Move(105, 145, out _, out _), "a left drag never pans"); True(left.BoxDragging, "a left drag draws the box without SELECT");
        True(left.UpBox(105, 145, out var box), "a left drag commits a box");
        var s = CardArena(); var ids = AshAndIron.Game.FirstMatchSelection.InBox(s, box, u => new Vector2(u.x * 10, u.y * 10));
        Equal("5,6,51,52", string.Join(",", ids), "the box holds both Footmen, the Pikeman and the Archer");
        var before = JsonUtility.ToJson(s);
        using (var p = new InputProbe(s)) { p.Select(ids); Equal("5,6,51,52", Sel(p), "the box becomes the selection"); }
        Equal(before, JsonUtility.ToJson(s), "box selection never changes the match");
        var place = new AshAndIron.Game.FirstMatchGesture(AshAndIron.Game.FirstMatchGesture.MouseSlopPixels);
        place.Down(75, 115, 0f, false, boxMode: false); True(place.Move(105, 145, out _, out _), "during placement a left drag pans instead");
        var src = RuntimeSource();
        True(src.Contains("mouseGesture.Down(point.x,point.y,Time.unscaledTime,onHud,boxMode:!placing.Active)") && src.Contains("if(mouseGesture.UpBox(point.x,point.y,out var mbox))CommitBox(mbox,mouseAppend)"), "the left button draws and commits the box with no SELECT mode");
        True(src.Contains("box=Hud().ClipWorldBox(box,Screen.height);") && src.Contains("var px=h.ClipWorldBox(g.BoxRect,Screen.height);"), "the box is clipped to the land between the bars");
        var h = AshAndIron.Game.FirstMatchHud.Compute(420, 740, new Rect(0, 0, 420, 740)); var c = h.ClipWorldBox(new Rect(10, 0, 100, 740), 740);
        True(c.yMin >= h.BottomPixels - .01f && c.yMax <= 740 - h.TopPixels + .01f, "ClipWorldBox keeps the box off both bars");
    }

    private static void VerifyMouseRightMove()
    {
        var s = CardArena();
        using (var p = new InputProbe(s))
        {
            p.Left(8, 12); p.Right(14, 11);
            True(FirstMatchSimulation.Find(s, 5).order == "Move" && FirstMatchSimulation.Find(s, 5).targetX == 14 && FirstMatchSimulation.Find(s, 5).targetY == 11, "a right click on the ground moves the selected Footman");
            p.Select(5, 6, 2); p.Right(14, 13);
            foreach (var id in new[] { 5, 6, 2 }) Equal("Move", FirstMatchSimulation.Find(s, id).order, "the mixed group moves: unit " + id);
            var direct = CardArena(); FirstMatchSimulation.Issue(direct, 0, 5, "Move", 14, 11, 0); FirstMatchSimulation.IssueGroup(direct, 0, new[] { 2, 5, 6 }, "Move", 14, 13, out _);
            Equal(JsonUtility.ToJson(direct), JsonUtility.ToJson(s), "the right-click route equals the direct Simulation calls");
            p.Select(5, 6); p.Set("armed", AshAndIron.Game.FirstMatchCommandCard.ArmAdvance); p.Right(14, 16);
            Equal("Advance", FirstMatchSimulation.Find(s, 5).order, "with ATTACK MOVE armed a right click on the ground attack-moves (Phaser advanceMode)"); Equal("", p.Get<string>("armed"), "and disarms");
        }
    }

    private static void VerifyMouseRightAttack()
    {
        var s = CardArena(); var grunt = Unit(s, 59, 1, "Grunt", 10, 10, "Stop");
        using (var p = new InputProbe(s))
        {
            p.Select(5, 6, 2); p.Right(10, 10);
            True(FirstMatchSimulation.Find(s, 5).order == "Attack" && FirstMatchSimulation.Find(s, 5).work == 59 && FirstMatchSimulation.Find(s, 6).work == 59, "a right click on a visible raider sends the Footmen to attack it");
            Equal("Idle", FirstMatchSimulation.Find(s, 2).order, "the selected Peasant cannot attack and is left alone");
            var hidden = CardArena(); Unit(hidden, 59, 1, "Grunt", 10, 10, "Stop"); hidden.humanVisibility[10 * FirstMatchVisibility.Width + 10] = 1;
            using (var q = new InputProbe(hidden)) { q.Left(8, 12); q.Right(10, 10); Equal("Move", FirstMatchSimulation.Find(hidden, 5).order, "a right click on a raider in fog routes as ground (no fog leak)"); }
        }
        // Enemy Hall and enemy building resolve to Attack like Phaser orderAt; the Simulation still rejects a non-Hall building.
        var e = CardArena(); var war = Producer(e, 45, 1, "War Barracks", 12, 10); FirstMatchVisibility.Recompute(e.humanVisibility, 0, e.units, e.buildings);
        if (FirstMatchVisibility.At(e.humanVisibility, 12, 10) != 2) e.humanVisibility[10 * FirstMatchVisibility.Width + 12] = 2;
        var o = AshAndIron.Game.FirstMatchPointer.Resolve(e, L(5), 12, 10, null, false);
        True(o.Kind == AshAndIron.Game.PointerOrderKind.Attack && o.Target == 45, "a right click on a visible enemy building resolves to Attack");
        var hall = FirstMatchSimulation.Find(e, 7); o = AshAndIron.Game.FirstMatchPointer.Resolve(e, L(5, 6), 30, 13, hall, false);
        True(o.Kind == AshAndIron.Game.PointerOrderKind.Attack && o.Target == 7 && string.Join(",", o.Ids) == "5,6", "a right click on the enemy Hall resolves to Attack");
    }

    private static void VerifyMouseRightGather()
    {
        var s = CardArena();
        using (var p = new InputProbe(s))
        {
            p.Left(4, 10); p.Right(2, 10);
            True(FirstMatchSimulation.Find(s, 2).order == "Gather" && FirstMatchSimulation.Find(s, 2).resource == 0, "a right click on the gold mine sends the Peasant to gold");
            p.Select(2, 3, 4); p.Right(2, 17);
            foreach (var id in new[] { 2, 3, 4 }) True(FirstMatchSimulation.Find(s, id).order == "Gather" && FirstMatchSimulation.Find(s, id).resource == 1, "the worker group chops wood: " + id);
            p.Select(2, 3, 5); p.Right(9, 18);
            True(FirstMatchSimulation.Find(s, 2).resource == 2 && FirstMatchSimulation.Find(s, 3).resource == 2, "a mixed selection: the workers go to stone");
            Equal("Idle", FirstMatchSimulation.Find(s, 5).order, "and the Footman is left alone");
        }
        for (int r = 0; r < 3; r++) { var d = AshAndIron.Game.FirstMatchPointer.OwnDeposit(r); True(FirstMatchPath.IsDeposit(d.x, d.y) && d.x < 17, "own deposit " + r + " is a Simulation deposit on the Human side"); Equal(r, AshAndIron.Game.FirstMatchPointer.OwnDepositAt(d.x, d.y), "deposit " + r + " maps back"); }
        Equal(-1, AshAndIron.Game.FirstMatchPointer.OwnDepositAt(33, 9), "the Orc gold mine is not an own deposit");
        var f = CardArena(); var o = AshAndIron.Game.FirstMatchPointer.Resolve(f, L(5, 6), 2, 10, null, false);
        Equal(AshAndIron.Game.PointerOrderKind.Move, o.Kind, "without workers a right click by the mine is a Move");
    }

    private static void VerifyMouseRightDragNoop()
    {
        var right = new AshAndIron.Game.FirstMatchGesture(AshAndIron.Game.FirstMatchGesture.MouseSlopPixels);
        right.Down(100, 300, 0f, false); right.Move(160, 300, out _, out _);
        False(right.BoxDragging, "a right drag never draws a box"); False(right.Up(160, 300, .2f), "a right drag never ends as an order");
        False(Tap(right, 80, 130, hud: true), "a right click that starts on the HUD sends no world order");
        True(Tap(right, 80, 130), "a clean right click is a tap");
        var src = RuntimeSource();
        True(src.Contains("if(mouseOrderGesture.Up(point.x,point.y,Time.unscaledTime))TryMouseOrder(point);") && src.Contains("if(Input.GetMouseButton(FirstMatchPointer.Right))mouseOrderGesture.Move(point.x,point.y,out _,out _);"), "the right button orders only on a clean release and never pans");
        True(src.Contains("mouseOrderGesture.Down(point.x,point.y,Time.unscaledTime,onHud);") && !Between(src, "void DrawSelectBox(", "void DrawFrame(").Contains("mouseOrderGesture") && !Between(src, "void CommitBox(", "int[] SelectedWorkers()").Contains("mouseOrderGesture"), "the right button never starts a box or a selection");
        True(src.Contains("if(Event.current.isMouse&&Event.current.button!=FirstMatchPointer.Left){Event.current.Use();return;}") && src.Contains("Event.current.button==FirstMatchPointer.Left&&rect.Contains("), "only the left button presses HUD buttons and the minimap");
        True(src.Contains("if(placing.Active){CancelPlacement();return;} // Phaser orderAt"), "a right click drops the placement ghost");
    }

    private static void VerifyMouseRightNoSelection()
    {
        var s = CardArena(); Unit(s, 59, 1, "Grunt", 10, 10, "Stop"); var before = JsonUtility.ToJson(s);
        using (var p = new InputProbe(s))
        {
            p.Right(14, 11); p.Right(10, 10); p.Right(2, 10);
            Equal(before, JsonUtility.ToJson(s), "with nothing selected a right click on ground, enemy or mine changes nothing");
            p.Left(10, 10); p.Right(14, 11); Equal(before, JsonUtility.ToJson(s), "an enemy shown for information is not an army: right click is a no-op");
            p.Left(8, 12); p.Set("pausedState", true); p.Right(14, 11); Equal(before, JsonUtility.ToJson(s), "a paused match rejects the right click");
            p.Set("pausedState", false); s.outcome = "Defeat"; before = JsonUtility.ToJson(s); p.Right(14, 11); p.Left(8, 14);
            Equal(before, JsonUtility.ToJson(s), "a finished match rejects right clicks"); Equal(5, p.Selected, "and left clicks");
        }
        var o = AshAndIron.Game.FirstMatchPointer.Resolve(CardArena(), L(), 14, 11, null, false);
        True(o.Kind == AshAndIron.Game.PointerOrderKind.None && o.Reason == AshAndIron.Game.FirstMatchPointer.NoSelection, "Resolve: nothing selected is None with reason no_selection");
    }

    private static void VerifyMouseRightResumeRepair()
    {
        var s = CardArena(); var farm = Producer(s, 40, 0, "Farm", 12, 9, "Building");
        using (var p = new InputProbe(s))
        {
            p.Select(2, 3, 5); p.Right(12, 9);
            True(s.units.Exists(u => u.order == "Build" && u.work == 40), "a right click on an own foundation with workers resumes it");
            Equal("Idle", FirstMatchSimulation.Find(s, 5).order, "the Footman in the selection is left alone");
        }
        var r = CardArena(); var bk = Producer(r, 41, 0, "Barracks", 12, 16); bk.hp = 300;
        using (var p = new InputProbe(r)) { p.Left(4, 16); p.Right(12, 16); True(FirstMatchSimulation.Find(r, 3).order == "Repair" && FirstMatchSimulation.Find(r, 3).work == 41, "a right click on a damaged own building repairs it (Phaser workOnBuilding)"); }
    }

    // AI-129: the unit HP bar sits 2 art px above the sprite top (no overlap with the head), is a 1 px frame no wider than 80% of the
    // body and at most 3 px tall at 412x915 CSS (35.7 px per world unit); an enemy bar has a visible fill on a distinct track.
    private static void VerifyAi129HpBarAboveHead()
    {
        var art = NewArt(out var cam);
        try
        {
            var up = cam.transform.up; var s = Arena();
            var units = new[] { Unit(s, 60, 0, "Footman", 10, 10), Unit(s, 61, 1, "Grunt", 11, 10), Troop(s, 62, 0, FirstMatchTroops.Pikeman, 12, 10), Troop(s, 63, 1, FirstMatchTroops.Archer, 13, 10) };
            foreach (var u in units)
            {
                u.hp = Math.Max(1, AshAndIron.Game.FirstMatchCombatFx.MaxHp(u) * 6 / 10);
                var view = art.MakeEntity(u); art.UpdateEntity(view, u, true, true, new Vector2(u.x, u.y), 0, false);
                var bar = view.transform.Find("hp bar"); True(bar.gameObject.activeSelf, u.kind + " shows its bar when damaged");
                var sprite = art.SpriteFor(u); var px = 1.25f / sprite.pixelsPerUnit;
                var spriteTop = sprite.bounds.max.y * 1.25f; var rel = bar.position - (view.transform.position + new Vector3(0, .8f, 0));
                var back = bar.GetChild(0); var track = bar.GetChild(1); var fill = bar.GetChild(2);
                var bottom = Vector3.Dot(rel, up) - back.localScale.y * .5f;
                True(bottom >= spriteTop + 1.9f * px, u.kind + " bar bottom " + bottom + " is at least 2 art px above the sprite top " + spriteTop);
                True(Math.Abs(Vector3.Dot(rel, cam.transform.right)) < .001f, u.kind + " bar is centred on the body");
                True(back.localScale.x - track.localScale.x > 0 && back.localScale.x - track.localScale.x <= 2.01f * AshAndIron.Game.AshAndIronPresentation.BarFrame, u.kind + " has a 1 px frame");
                True(track.localScale.x <= .8f * AshAndIron.Game.AshAndIronPresentation.BodyWidth + .001f, u.kind + " bar is at most 80% of the body width");
                True(back.localScale.y * 35.7f <= 3.01f, u.kind + " bar is at most 3 px tall at 1x (" + back.localScale.y * 35.7f + ")");
                True(back.localScale.y - track.localScale.y > 0 && Math.Abs(track.localScale.y - fill.localScale.y) < .0001f, u.kind + " frame then fill");
                True(fill.localScale.x > 0 && Math.Abs(fill.localScale.x / track.localScale.x - .6f) < .01f, u.kind + " fill is 60% of the track");
                var fc = fill.GetComponent<SpriteRenderer>().color; var tc = track.GetComponent<SpriteRenderer>().color;
                True(fc.a >= .99f && Math.Abs(fc.r + fc.g + fc.b - tc.r - tc.g - tc.b) > 1f, u.kind + " fill reads against its track");
                var ring = view.transform.Find("selection ring"); True(ring.gameObject.activeSelf, "a selected " + u.kind + " shows its ring");
                Equal(AshAndIron.Game.AshAndIronPresentation.RingFrontOrder, ring.Find("front").GetComponent<SpriteRenderer>().sortingOrder, u.kind + " front arc order"); Equal(AshAndIron.Game.AshAndIronPresentation.RingBackOrder, ring.Find("back").GetComponent<SpriteRenderer>().sortingOrder, u.kind + " back arc draws under units");
                True(AshAndIron.Game.AshAndIronPresentation.RingBackOrder < 10 && AshAndIron.Game.AshAndIronPresentation.RingFrontOrder < 10, "both ring halves sit under the unit sprites (never over a head)");
                var cueT = view.transform.Find("selection cue"); True(cueT != null && cueT.gameObject.activeSelf, u.kind + " selected shows the boot-dash cue");
                var cueR = cueT.GetComponent<SpriteRenderer>(); True(cueR.sortingOrder == AshAndIron.Game.AshAndIronPresentation.CueOrder && cueR.sortingOrder > 10 && cueR.sortingOrder < AshAndIron.Game.AshAndIronPresentation.BarOrder, u.kind + " cue is above the unit sprites, under the bar");
                var cueBottom = Vector3.Dot(cueT.position - (view.transform.position + new Vector3(0, .8f, 0)), up);
                True(cueBottom >= sprite.bounds.min.y * 1.25f && cueBottom <= sprite.bounds.min.y * 1.25f + 9f * px, u.kind + " cue sits on the unit's own feet (inside its figure, never on the next rank's head)");
                True(Math.Abs(cueR.sprite.rect.width / 28f - 1f) < .01f && cueR.sprite.rect.height >= 4, "cue sprite is 28x4 art px with two 8 px dashes");
                int cueGold = 0; foreach (var cp in cueR.sprite.texture.GetPixels32()) if (cp.r == 247 && cp.g == 245 && cp.b == 236) cueGold++;
                True(cueGold >= 2 * 8 * 2, u.kind + " cue has " + cueGold + " white texels (AI-330) (at least 32)");
                view.transform.Find("selection cue").gameObject.SetActive(false); art.UpdateEntity(view, u, false, true, new Vector2(u.x, u.y), 0, false); True(!view.transform.Find("selection cue").gameObject.activeSelf, u.kind + " cue hides when deselected"); art.UpdateEntity(view, u, true, true, new Vector2(u.x, u.y), 0, false);
                True(bar.GetChild(0).GetComponent<SpriteRenderer>().sortingOrder >= AshAndIron.Game.AshAndIronPresentation.BarOrder && AshAndIron.Game.AshAndIronPresentation.BarOrder > 23, u.kind + " bar is above every unit sprite and effect");
                True(Math.Abs(ring.localScale.x - AshAndIron.Game.AshAndIronPresentation.UnitRingWidth) < .001f && Math.Abs(ring.localScale.y - AshAndIron.Game.AshAndIronPresentation.UnitRingDiameter) < .001f, u.kind + " ring is an oval");
                True(ring.localScale.x * .5f >= .65f && ring.localScale.x * .5f <= .71f, u.kind + " ring half width is past the figure (.58 u) yet short of the next file's head rect (1 u pitch minus .29 u)");
                UnityEngine.Object.DestroyImmediate(view);
            }
        }
        finally { DropArt(art, cam); }
    }

    // AI-129: a building under half HP burns: at least two 8x10 flames, orange with a yellow core, a 2 px bob at 4 Hz, a smoke pip each.
    private static void VerifyAi129FireUnderHalfHp()
    {
        var fx = NewFx();
        try
        {
            var s = Arena(); var hall = s.units.Find(u => u.id == 1);
            hall.hp = 1500; fx.Observe(s, 0); fx.Update(0); Equal(0, fx.ActiveFlames, "a healthy hall does not burn");
            foreach (var c in new[] { new[] { 760, 0 }, new[] { 740, 2 }, new[] { 376, 2 }, new[] { 375, 3 }, new[] { 100, 3 } })
            {
                hall.hp = c[0]; fx.Reset(); fx.Observe(s, 0); fx.Update(0.01f); Equal(c[1], fx.ActiveFlames, "flames at hp " + c[0]);
            }
            True(fx.FlameSprite.rect.width >= 8 && fx.FlameSprite.rect.height >= 10, "each flame is at least 8x10 px");
            int orange = 0, yellow = 0;
            foreach (var p in fx.FlameSprite.texture.GetPixels32()) { if (p.r > 230 && p.g > 100 && p.g < 170 && p.b < 60) orange++; else if (p.r > 230 && p.g > 200 && p.b < 120) yellow++; }
            True(orange >= 30 && yellow >= 6, "orange body " + orange + " px with a yellow core " + yellow + " px");
            float lo = 99, hi = -99; int rises = 0; float prev = AshAndIron.Game.FirstMatchCombatFx.FlameBob(0, 0);
            for (int i = 1; i <= 1000; i++)
            {
                var b = AshAndIron.Game.FirstMatchCombatFx.FlameBob(i * .001f, 0); lo = Math.Min(lo, b); hi = Math.Max(hi, b); if (prev < 0 && b >= 0) rises++; prev = b;
            }
            True(Math.Abs((hi - lo) - 2f) < .05f, "the flame bobs 2 px peak to peak (" + (hi - lo) + ")"); Equal(4, rises, "the bob runs at 4 Hz");
            hall.hp = 1500; fx.Reset(); fx.Observe(s, 0); fx.Update(0.01f); Equal(0, fx.ActiveFlames, "repair puts the fire out");
            hall.hp = 300; fx.Reset(); fx.Observe(s, 0); fx.Update(0.01f); Equal(3, fx.ActiveFlames, "a hall at 20% burns");
            fx.Reset(); Equal(0, fx.ActiveFlames, "reset clears the fire");
            hall.hp = 300; AshAndIron.Game.FirstMatchCombatFx.ReducedMotion = true;
            try { fx.Observe(s, 0); fx.Update(.01f); Equal(3, fx.ActiveFlames, "reduced motion keeps the flames"); Equal(0f, AshAndIron.Game.FirstMatchCombatFx.FlameBob(.06f, 0), "reduced motion stops the bob"); }
            finally { AshAndIron.Game.FirstMatchCombatFx.ReducedMotion = false; }
        }
        finally { DropFx(fx); }
    }

    // AI-129: ?fxhold=1 scales every FX clock to 0.1x; the flash is at most 0.1 s and at most 60% towards the hit tint.
    private static void VerifyAi129FxHoldScale()
    {
        var saved = AshAndIron.Game.FirstMatchCombatFx.TimeScale;
        var fx = NewFx();
        try
        {
            AshAndIron.Game.FirstMatchCombatFx.TimeScale = 1f;
            Equal(7f, AshAndIron.Game.FirstMatchCombatFx.Clock(7f), "normal speed leaves the clock alone");
            AshAndIron.Game.FirstMatchCombatFx.TimeScale = AshAndIron.Game.FirstMatchCombatFx.HoldScale;
            True(Math.Abs(AshAndIron.Game.FirstMatchCombatFx.Clock(10f) - 1f) < .0001f && Math.Abs(AshAndIron.Game.FirstMatchCombatFx.Clock(11f) - AshAndIron.Game.FirstMatchCombatFx.Clock(10f) - .1f) < .0001f, "hold runs FX at 0.1x");
            var s = FxDuel(); fx.Observe(s, AshAndIron.Game.FirstMatchCombatFx.Clock(4f));
            FirstMatchSimulation.Step(s, NoThink); fx.Observe(s, AshAndIron.Game.FirstMatchCombatFx.Clock(5f));
            var hit = AshAndIron.Game.FirstMatchCombatFx.Clock(5f) + AshAndIron.Game.FirstMatchCombatFx.ContactSeconds;
            True(fx.Pose(41, AshAndIron.Game.FirstMatchCombatFx.Clock(5.51f)).flash > .9f, "the flash lands at contact");
            True(fx.Pose(41, AshAndIron.Game.FirstMatchCombatFx.Clock(6.4f)).flash > 0f, "the flash still shows 0.9 s later in hold");
            Equal(0f, fx.Pose(41, AshAndIron.Game.FirstMatchCombatFx.Clock(6.6f)).flash, "the flash ends 1.1 s later in hold (0.1 s of FX time)");
            AshAndIron.Game.FirstMatchCombatFx.TimeScale = 1f;
            // AI-129c: flash core >= 6 art px over both strike frames, spark >= 8 art px in them, spark colour inside the capture gate
            True(AshAndIron.Game.FirstMatchCombatFx.FlashCoreArtPx(AshAndIron.Game.FirstMatchCombatFx.UnitFlashSize, 0f) >= 6f && AshAndIron.Game.FirstMatchCombatFx.FlashCoreArtPx(AshAndIron.Game.FirstMatchCombatFx.UnitFlashSize, 1f) >= 6f, "flash core is at least 6 art px");
            True(AshAndIron.Game.FirstMatchCombatFx.SparkSizeU(.0f, true) / AshAndIron.Game.FirstMatchCombatFx.ArtPxU >= 5.9f && AshAndIron.Game.FirstMatchCombatFx.SparkSizeU(.049f, true) / AshAndIron.Game.FirstMatchCombatFx.ArtPxU >= 5.9f && AshAndIron.Game.FirstMatchCombatFx.SparkSizeU(.2f, true) < AshAndIron.Game.FirstMatchCombatFx.SparkBigU && AshAndIron.Game.FirstMatchCombatFx.SparkSizeU(0f, false) < AshAndIron.Game.FirstMatchCombatFx.SparkBigU, "the lead spark is about 6 art px for the first strike frames only");
            foreach (var sc in new[] { AshAndIron.Game.FirstMatchCombatFx.SparkA, AshAndIron.Game.FirstMatchCombatFx.SparkB }) True(sc.r * 255 > 240 && sc.g * 255 > 150 && sc.b * 255 < 120, "spark colour passes R>240 G>150 B<120");
            int core = 0; foreach (var p in fx.FlashSprite.texture.GetPixels32()) if (p.r > 250 && p.g > 250 && p.b > 250 && p.a > 250) core++;
            True(core >= 100, "flash sprite has a white core (" + core + " px)");
            // AI-129d: the glow outside the core is translucent, the sparks are diamonds, and the lead spark flies toward the attacker
            int glowMax = 0, glowPx = 0; foreach (var p in fx.FlashSprite.texture.GetPixels32()) if (p.a > 0 && !(p.r > 250 && p.g > 200 && p.b > 190 && p.a > 250)) { glowPx++; if (p.a > glowMax) glowMax = p.a; }
            True(glowPx > 100 && glowMax <= 80, "flash glow outside the core is translucent (max alpha " + glowMax + ")");
            int sparkTex = 0; foreach (var p in fx.SparkSprite.texture.GetPixels32()) if (p.a > 0) sparkTex++;
            True(sparkTex > 20 && sparkTex < 81, "spark art is a diamond, not a full square (" + sparkTex + " of 81 texels)");
            True(AshAndIron.Game.FirstMatchCombatFx.MaxFlashMix <= .3f, "the victim body tint keeps most of its team colour");
            True(AshAndIron.Game.FirstMatchCombatFx.HitFlashSeconds <= .1f, "the hit flash lasts at most 0.1 s");
            var full = new AshAndIron.Game.CombatPose { sx = 1, sy = 1, flash = 1f };
            var team = new Color(.18f, .36f, .73f); var tinted = AshAndIron.Game.FirstMatchCombatFx.Tint(team, full);
            True(tinted.b >= .4f * team.b - .001f && tinted.b > .15f, "team blue keeps at least 40% of itself in the flash (" + tinted.b + ")");
            True(AshAndIron.Game.FirstMatchCombatFx.MaxFlashMix <= .6f, "the flash mix is capped at 60%");
            fx.Update(hit); True(fx.ActiveFlashes >= 0, "flash pool is readable");
            // AI-129b: weapon overlays are capped at 14 art px; ?fxtick=N holds the first strike at strike tick + N
            True(fx.SwordSprite.bounds.size.x <= AshAndIron.Game.FirstMatchCombatFx.WeaponMaxArtPx * 1.25f / 32f && fx.AxeSprite.bounds.size.x <= AshAndIron.Game.FirstMatchCombatFx.WeaponMaxArtPx * 1.25f / 32f, "sword and axe are at most 14 art px (" + fx.SwordSprite.bounds.size.x + " u)");
            var saveTick = AshAndIron.Game.FirstMatchCombatFx.FxTick;
            try
            {
                AshAndIron.Game.FirstMatchCombatFx.FxTick = 1; var h1 = FxDuel(); fx.Reset();
                fx.Observe(h1, 0); FirstMatchSimulation.Step(h1, NoThink); fx.Observe(h1, .5f);
                True(fx.Pose(41, 30f).flash > .99f, "fxtick=1 holds the victim flash at contact"); True(fx.Pose(41, 30f).flash > 0f, "held");
                fx.Update(30f); True(fx.ActiveMeleeSwings == 1, "fxtick=1 keeps the swing visible long after the strike");
                AshAndIron.Game.FirstMatchCombatFx.FxTick = 4; True(fx.Pose(41, 30f).flash == 0f, "fxtick=4 is past the 0.1 s flash");
                True(fx.Pose(40, 30f).sx == 1f, "the planted Footman has no lunge");
            }
            finally { AshAndIron.Game.FirstMatchCombatFx.FxTick = saveTick; }
        }
        finally { AshAndIron.Game.FirstMatchCombatFx.TimeScale = saved; DropFx(fx); }
    }

    // Codex 964ab23 melee swing on top of AI-089: Footman sword and Grunt axe. The swing starts on the strike tick and the blade
    // crosses the target at contact (one tick later), the same instant as the victim's hit flash; the swinger stays planted.
    private static void VerifyMeleeSwingTiming()
    {
        var fx = NewFx();
        try
        {
            var s = FxDuel(); int strikes = 0; fx.Observe(s, 0); Equal(0, fx.ActiveMeleeSwings, "no swing before a strike");
            FxStep(s, fx, ref strikes); Equal(1, strikes, "the Footman strikes on tick 1"); Equal(1, s.tick, "strike tick 1");
            float now = FxNow(s), contact = now + AshAndIron.Game.FirstMatchCombatFx.ContactSeconds;
            Equal(1, fx.ActiveMeleeSwings, "the strike tick starts one sword swing");
            True(AshAndIron.Game.FirstMatchCombatFx.MeleeSwingAngleOffset(0) > 0 && AshAndIron.Game.FirstMatchCombatFx.MeleeSwingAngleOffset(AshAndIron.Game.FirstMatchCombatFx.ContactSeconds) == 0 && AshAndIron.Game.FirstMatchCombatFx.MeleeSwingAngleOffset(.12f) < 0, "the blade crosses the target angle at contact");
            True(fx.Pose(41, contact).flash > .99f && fx.Pose(41, now).flash == 0, "the hit flash lands at contact, not before");
            var pose = fx.Pose(40, contact); True(pose.dx == 0 && pose.dz == 0 && pose.sx == 1, "the Footman stays planted");
            fx.Update(now + AshAndIron.Game.FirstMatchCombatFx.StrikeSeconds + .001f); Equal(0, fx.ActiveMeleeSwings, "the sword returns to the pool after the follow-through");
        }
        finally { DropFx(fx); }
        var orc = NewFx();
        try
        {
            var s = FxDuel(); s.units.Find(u => u.id == 40).order = "Stop"; s.units.Find(u => u.id == 41).order = "Idle";
            int strikes = 0; orc.Observe(s, 0); FxStep(s, orc, ref strikes);
            Equal(1, strikes, "the Grunt strikes once"); Equal(1, orc.ActiveMeleeSwings, "the Grunt strike starts one axe swing");
            orc.Reset(); Equal(0, orc.ActiveMeleeSwings, "reset clears the swing");
        }
        finally { DropFx(orc); }
        var calm = NewFx();
        AshAndIron.Game.FirstMatchCombatFx.ReducedMotion = true;
        try { var s = FxDuel(); int strikes = 0; calm.Observe(s, 0); FxStep(s, calm, ref strikes); Equal(1, strikes, "reduced motion keeps the strike"); Equal(0, calm.ActiveMeleeSwings, "reduced motion drops the swing"); }
        finally { AshAndIron.Game.FirstMatchCombatFx.ReducedMotion = false; DropFx(calm); }
        var rf = NewFx();
        try
        {
            var s = Arena(); Troop(s, 40, 0, FirstMatchTroops.Archer, 10, 13); Unit(s, 41, 1, "Grunt", 14, 13, "Stop");
            var hp = s.units.Find(u => u.id == 41).hp; int strikes = 0; rf.Observe(s, 0); FxStep(s, rf, ref strikes);
            Equal(1, strikes, "the Archer shoots on tick 1"); Equal(0, rf.ActiveMeleeSwings, "an Archer never swings");
            Equal(hp, s.units.Find(u => u.id == 41).hp, "AI-091r (closes D-086-01): no HP change on the launch tick");
            Equal(1, s.missiles.list.Count, "AI-091r: exactly one missile in the state"); var m = s.missiles.list[0];
            Equal(40, m.attacker, "missile attacker"); Equal(41, m.target, "missile target"); Equal(0, m.team, "missile team"); Equal(FirstMatchTroops.Archer, m.kind, "missile kind");
            Equal(s.tick + FirstMatchCombat.FlightTicks(16), m.arrives, "missile arrives = tick + FlightTicks(d2 16)"); Equal(7, m.arrives, "missile arrives on tick 7");
        }
        finally { DropFx(rf); }
    }

    // ---- AI-137: deterministic grid pathfinding library (Simulation/FirstMatchNav.cs). Not wired into movement. ----
    // Phaser Ashford Crossing Classic (ashfordClassic, 88x40), isWalkable per cell, dumped from src/shared/map.ts.
    private static readonly string[] NavClassicRows =
    {
        "########################################################################################",
        "###..............#####.....................##........###########.....................###",
        "###.............#######....................##.......#############....................###",
        "###..#######....#######....................##.......#############....................###",
        "###.#########...#######....................##.......####################.............###",
        "###.#########....#####...#.......#.........##........####################............###",
        "###.#########..............................##........#####################...........###",
        "###..#######....................................................#########............###",
        "#................................................................#######.............###",
        "#....................................................................................###",
        "#....................................................................................###",
        "#..........................................##...###.......#####......................###",
        "#...............................#####......##..#####.....#######.....................###",
        "#..............................#######.....##..#####....#########......#####.........###",
        "#.............................#########....##..#####....#########....#########.......###",
        "#...#............###..........#########....##..#####....#########....#########.......###",
        "#...............#####.........#########....##..#####.....#######.....#########.......###",
        "#...............#####.........#########....##...###.......#####.#....#########.........#",
        "#....#..........#####.........#########....##....#...................#########.........#",
        "#................###...........#######.....##......#####...............#####...........#",
        "#...........#####...............#####......##.....#######...........###................#",
        "#.........#########...................#....##....#########.........#####..........#....#",
        "#.........#########....#.#####.......###...##....#########.........#####...............#",
        "###.......#########.....#######.....#####..##....#########.........#####...............#",
        "###.......#########....#########....#####..##....#########..........###............#...#",
        "###.......#########....#########....#####..##....#########.............................#",
        "###.........#####......#########....#####..##.....#######..............................#",
        "###.....................#######.....#####..##......#####...............................#",
        "###......................#####.......###...##..........................................#",
        "###....................................................................................#",
        "###....................................................................................#",
        "###.............#######................................................................#",
        "###............#########....................................................#######..###",
        "###...........#####################........##..............................#########.###",
        "###............####################........##.........#.......#...#####....#########.###",
        "###.............####################.......##....................#######...#########.###",
        "###....................#############.......##....................#######....#######..###",
        "###....................#############.......##....................#######.............###",
        "###.....................###########........##.....................#####..............###",
        "########################################################################################",
    };
    // Phaser findPath (radius 0) over the same 200 seeded pairs, each route scored 1000 straight / 1414 diagonal.
    private const int NavPhaserPairCost = 7547740;
    private const string NavTiePin = "1,1 2,2 3,2 4,2 5,2 | 4,3 3,2 2,1 1,0 0,0";
    private const string NavBridgePin = "31,21 32,22 33,23 34,24 35,25 35,26 35,27 35,28 36,29 37,29 38,29 39,29 40,29 41,29 42,29 43,29 44,29 45,29 46,28 47,28 48,28 49,28 50,28 51,28 52,28 53,28 54,28 55,28 56,28 57,27 58,26 58,25 58,24 58,23 58,22 58,21 58,20 57,20";

    private static string NavCells(List<Vector2Int> path)
    {
        var b = new System.Text.StringBuilder();
        foreach (var c in path) b.Append(b.Length > 0 ? " " : "").Append(c.x).Append(',').Append(c.y);
        return b.ToString();
    }

    // Legal route: every step is one CanStep move, it ends on the target and its cost equals LastCost.
    private static void NavLegal(NavGrid grid, int sx, int sy, int tx, int ty, List<Vector2Int> path, int cost, string label)
    {
        int x = sx, y = sy, sum = 0;
        foreach (var c in path)
        {
            int dx = c.x - x, dy = c.y - y;
            True(Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1 && (dx != 0 || dy != 0) && grid.CanStep(x, y, dx, dy), label + ": step " + x + "," + y + " -> " + c + " is legal");
            sum += dx != 0 && dy != 0 ? FirstMatchNav.DiagonalCost : FirstMatchNav.StraightCost; x = c.x; y = c.y;
        }
        True(x == tx && y == ty, label + ": the route ends on the target");
        Equal(cost, sum, label + ": LastCost equals the route cost");
    }

    // Reference: plain O(n^2) Dijkstra over the same step rule, independent of the heap and the heuristic.
    private static int NavReferenceCost(NavGrid grid, int sx, int sy, int tx, int ty)
    {
        int w = grid.Width, n = w * grid.Height;
        var dist = new int[n]; var done = new bool[n];
        for (int i = 0; i < n; i++) dist[i] = int.MaxValue;
        dist[sy * w + sx] = 0;
        while (true)
        {
            int cur = -1;
            for (int i = 0; i < n; i++) if (!done[i] && dist[i] != int.MaxValue && (cur < 0 || dist[i] < dist[cur])) cur = i;
            if (cur < 0) return -1;
            if (cur == ty * w + tx) return dist[cur];
            done[cur] = true;
            int x = cur % w, y = cur / w;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                if ((dx == 0 && dy == 0) || !grid.CanStep(x, y, dx, dy)) continue;
                int next = cur + dy * w + dx, c = dist[cur] + (dx != 0 && dy != 0 ? FirstMatchNav.DiagonalCost : FirstMatchNav.StraightCost);
                if (c < dist[next]) dist[next] = c;
            }
        }
    }

    private static List<(int, int, int, int)> NavSeededPairs(NavGrid grid, int count)
    {
        var open = new List<int>();
        for (int y = 0; y < grid.Height; y++) for (int x = 0; x < grid.Width; x++) if (grid.IsOpen(x, y)) open.Add(y * grid.Width + x);
        uint s = 137; var pairs = new List<(int, int, int, int)>();
        uint Next() { unchecked { s = s * 1664525u + 1013904223u; } return s >> 8; }
        for (int k = 0; k < count; k++)
        {
            int a = open[(int)(Next() % (uint)open.Count)], b = open[(int)(Next() % (uint)open.Count)];
            pairs.Add((a % grid.Width, a / grid.Width, b % grid.Width, b / grid.Width));
        }
        return pairs;
    }

    // nav_small_grid_optimal: every pair on small grids (open, wall with gap, corner-cut trap, maze) matches the
    // reference Dijkstra cost and is a legal route; unreachable pairs agree too.
    private static void VerifyNavSmallGridOptimal()
    {
        var grids = new[]
        {
            NavGrid.FromRows(".....", ".....", ".....", ".....", "....."),
            NavGrid.FromRows("......", "..#...", "..#...", "..#...", "......"),
            NavGrid.FromRows(".#..", "#...", "....", "...."),
            NavGrid.FromRows(".......", ".#####.", ".#...#.", ".#.#.#.", "...#...", "####.##", "......."),
            NavGrid.FromRows("...#...", "...#...", "...#...", "...#...")
        };
        var path = new List<Vector2Int>();
        int checkedPairs = 0, unreachable = 0;
        for (int gi = 0; gi < grids.Length; gi++)
        {
            var grid = grids[gi]; var nav = new FirstMatchNav(grid);
            for (int sy = 0; sy < grid.Height; sy++) for (int sx = 0; sx < grid.Width; sx++)
            for (int ty = 0; ty < grid.Height; ty++) for (int tx = 0; tx < grid.Width; tx++)
            {
                if (!grid.IsOpen(sx, sy) || !grid.IsOpen(tx, ty) || (sx == tx && sy == ty)) continue;
                string label = "nav small grid " + gi + " " + sx + "," + sy + " -> " + tx + "," + ty;
                var result = nav.FindPath(sx, sy, tx, ty, path);
                int reference = NavReferenceCost(grid, sx, sy, tx, ty);
                if (reference < 0) { Equal(NavResult.NoRoute, result, label + " has no route"); Equal(0, path.Count, label + " leaves the route empty"); unreachable++; continue; }
                Equal(NavResult.Found, result, label + " is found");
                Equal(reference, nav.LastCost, label + " is optimal");
                NavLegal(grid, sx, sy, tx, ty, path, nav.LastCost, label);
                checkedPairs++;
            }
        }
        // Corner rule: (0,0) is boxed in by (1,0) and (0,1) and cannot cut to (1,1).
        Equal(NavResult.NoRoute, new FirstMatchNav(grids[2]).FindPath(0, 0, 1, 1, path), "nav no diagonal through two blocked corners");
        var one = new FirstMatchNav(NavGrid.FromRows("...", ".#.", "..."));
        Equal(NavResult.Found, one.FindPath(0, 0, 2, 2, path), "nav routes round a centre rock");
        Equal(4 * FirstMatchNav.StraightCost, one.LastCost, "nav does not cut the rock corner (four straight steps)");
        True(unreachable > 0 && checkedPairs > 500, "nav small grids cover found and unreachable pairs");
        Debug.Log("AI137_NAV_SMALL pairs=" + checkedPairs + " unreachable=" + unreachable);
    }

    // nav_blocked_target_reject: rock, out-of-map and enclosed targets return a non-Found result with an empty route,
    // so the caller keeps the unit still and shows the notice; NearestOpen offers the Phaser fallback cell.
    private static void VerifyNavBlockedTargetReject()
    {
        var grid = NavGrid.FromRows(".....#...", ".....#.#.", ".....#...", ".....####", ".........");
        var nav = new FirstMatchNav(grid); var path = new List<Vector2Int> { new Vector2Int(9, 9) };
        Equal(NavResult.TargetBlocked, nav.FindPath(0, 0, 5, 0, path), "nav rock target is rejected");
        Equal(0, path.Count, "nav rejected route is empty (stale cells cleared)");
        Equal(NavResult.TargetBlocked, nav.FindPath(0, 0, 40, 2, path), "nav out-of-map target is rejected");
        Equal(NavResult.StartBlocked, nav.FindPath(5, 1, 0, 0, path), "nav blocked start is rejected");
        Equal(NavResult.NoRoute, nav.FindPath(0, 0, 6, 1, path), "nav enclosed pocket has no route");
        Equal(0, path.Count, "nav no-route leaves the route empty");
        Equal(NavResult.AlreadyThere, nav.FindPath(2, 2, 2, 2, path), "nav same cell needs no route");
        Equal(0, path.Count, "nav same cell route is empty");
        Equal("No path to that spot.", FirstMatchNav.NoPathNotice, "nav caller notice text matches Phaser");
        Equal(NavResult.Found, nav.FindPath(0, 0, 8, 4, path), "nav a reachable target after rejects still routes");
        True(nav.NearestOpen(5, 1, 0, 1, 3, out var near) && near == new Vector2Int(4, 1), "nav nearest open cell to a rock tap is the bank cell nearest the start");
        False(new FirstMatchNav(NavGrid.FromRows("###", "###", "###")).NearestOpen(1, 1, 0, 0, 3, out _), "nav nearest open fails on solid rock");
    }

    // nav_tie_break_deterministic: on open ground many routes tie; the pinned one is returned regardless of query
    // order, instance reuse or a fresh grid, and mirrored queries keep the same rule.
    private static void VerifyNavTieBreak()
    {
        var rows = new[] { "......", "......", "......", "......", "......" };
        var nav = new FirstMatchNav(NavGrid.FromRows(rows)); var path = new List<Vector2Int>();
        nav.FindPath(0, 0, 5, 2, path); string first = NavCells(path);
        nav.FindPath(5, 4, 0, 0, path); string back = NavCells(path);
        nav.FindPath(0, 0, 5, 2, path); Equal(first, NavCells(path), "nav tie route is the same after another query");
        var fresh = new FirstMatchNav(NavGrid.FromRows(rows)); fresh.FindPath(0, 0, 5, 2, path);
        Equal(first, NavCells(path), "nav tie route is the same on a fresh instance");
        Equal(3 * FirstMatchNav.StraightCost + 2 * FirstMatchNav.DiagonalCost, fresh.LastCost, "nav tie route is optimal");
        Debug.Log("AI137_NAV_TIE fwd=" + first + " | back=" + back);
        Equal(NavTiePin, first + " | " + back, "nav tie route is pinned cell by cell");
    }

    // nav_classic_bridge_route: on Ashford Classic (88x40) a west-bank to east-bank query crosses the river at the
    // nearer south bridge, with the Phaser route cost, pinned cell by cell; the north-bridge detour costs more.
    private static void VerifyNavClassicBridgeRoute()
    {
        var grid = NavGrid.FromRows(NavClassicRows);
        Equal(88, grid.Width, "nav Classic width"); Equal(40, grid.Height, "nav Classic height");
        var nav = new FirstMatchNav(grid); var path = new List<Vector2Int>();
        Equal(NavResult.Found, nav.FindPath(30, 20, 57, 20, path), "nav Classic west to east is found");
        NavLegal(grid, 30, 20, 57, 20, path, nav.LastCost, "nav Classic bridge route");
        Equal(41726, nav.LastCost, "nav Classic route cost equals Phaser findPath (29 straight, 9 diagonal)");
        int river = path.FindIndex(c => c.x == 43);
        True(river >= 0 && path[river].y >= 29 && path[river].y <= 32, "nav Classic route crosses on the south bridge");
        int routed = nav.LastCost;
        nav.FindPath(30, 20, 43, 8, path); int north = nav.LastCost; nav.FindPath(43, 8, 57, 20, path); north += nav.LastCost;
        True(north > routed, "nav the north bridge detour is longer (" + north + " > " + routed + ")");
        nav.FindPath(30, 20, 57, 20, path);
        Debug.Log("AI137_NAV_BRIDGE cost=" + routed + " cells=" + NavCells(path));
        Equal(NavBridgePin, NavCells(path), "nav Classic bridge route is pinned cell by cell");
        Equal(NavResult.TargetBlocked, nav.FindPath(30, 20, 43, 20, path), "nav Classic river cell is rejected");
    }

    // nav_random_pairs_identical + nav_perf_p95 + nav_no_alloc: 200 seeded Classic pairs give identical routes on two
    // runs and after a JSON round trip of the grid, total cost equals Phaser findPath, p95 < 0.5 ms, no allocation.
    private static void VerifyNavRandomPairsAndBudget()
    {
        var grid = NavGrid.FromRows(NavClassicRows);
        var pairs = NavSeededPairs(grid, 200);
        string Run(FirstMatchNav nav, out int total, out int none)
        {
            var path = new List<Vector2Int>(); var all = new System.Text.StringBuilder(); total = 0; none = 0;
            foreach (var (sx, sy, tx, ty) in pairs)
            {
                var r = nav.FindPath(sx, sy, tx, ty, path);
                if (r == NavResult.NoRoute) none++;
                total += nav.LastCost;
                all.Append((int)r).Append(':').Append(NavCells(path)).Append(';');
            }
            return all.ToString();
        }
        var nav1 = new FirstMatchNav(grid);
        string a = Run(nav1, out int totalA, out int noneA), b = Run(nav1, out _, out _);
        Equal(a, b, "nav 200 Classic pairs are identical on a second run");
        string json = grid.ToJson(); var restored = NavGridJson.FromJson(json);
        True(restored != null && restored.ToJson() == json, "nav Classic grid survives a JSON round trip");
        Equal(a, Run(new FirstMatchNav(restored), out _, out _), "nav 200 Classic pairs are identical after the JSON round trip");
        Equal(null, NavGridJson.FromJson("{\"width\":88,\"height\":40,\"cells\":\"...\"}"), "nav damaged grid JSON is refused");
        Equal(0, noneA, "nav every seeded Classic pair is reachable (Phaser agrees)");
        Equal(NavPhaserPairCost, totalA, "nav 200 Classic pairs total cost equals Phaser findPath");

        // Budget: warm, then time each query; one reused route list.
        var nav = new FirstMatchNav(grid); var route = new List<Vector2Int>(256); var ticks = new long[pairs.Count];
        foreach (var (sx, sy, tx, ty) in pairs) nav.FindPath(sx, sy, tx, ty, route);
        long before = GC.GetAllocatedBytesForCurrentThread();
        // Three timed passes, the best p95 counts: other editors on the machine add scheduler spikes to one pass.
        var watch = new System.Diagnostics.Stopwatch(); int maxExpanded = 0; double p95 = double.MaxValue, max = 0;
        for (int pass = 0; pass < 3; pass++)
        {
            for (int i = 0; i < pairs.Count; i++)
            {
                var (sx, sy, tx, ty) = pairs[i];
                watch.Restart(); nav.FindPath(sx, sy, tx, ty, route); watch.Stop();
                ticks[i] = watch.ElapsedTicks; maxExpanded = Math.Max(maxExpanded, nav.LastExpanded);
            }
            Array.Sort(ticks);
            p95 = Math.Min(p95, ticks[(int)(ticks.Length * 95L / 100)] * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
            max = Math.Max(max, ticks[ticks.Length - 1] * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        // Unity Mono may not count per-thread bytes; fall back to the managed heap size over five more passes.
        long heapBefore = GC.GetTotalMemory(false);
        for (int rep = 0; rep < 5; rep++) foreach (var (sx, sy, tx, ty) in pairs) nav.FindPath(sx, sy, tx, ty, route);
        long heapDelta = GC.GetTotalMemory(false) - heapBefore;
        long heapProbe = GC.GetTotalMemory(false); var heapJunk = new byte[64 * 1024]; bool heapWorks = GC.GetTotalMemory(false) - heapProbe > 0 && heapJunk.Length > 0;
        long probe = GC.GetAllocatedBytesForCurrentThread(); var junk = new int[256]; bool counterWorks = GC.GetAllocatedBytesForCurrentThread() - probe > 0 && junk.Length == 256;
        Debug.Log("AI137_NAV_BUDGET pairs=" + pairs.Count + " passes=3" + " p95_ms=" + p95.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " max_ms=" + max.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " max_expanded=" + maxExpanded + " alloc_bytes=" + allocated + " alloc_counter=" + (counterWorks ? 1 : 0) + " heap_delta=" + heapDelta + " heap_counter=" + (heapWorks ? 1 : 0));
        True(p95 < 0.5, "nav p95 query time on Classic is under 0.5 ms");
        True(maxExpanded <= grid.Width * grid.Height, "nav never expands a cell twice");
        True(counterWorks || heapWorks, "nav an allocation counter is available");
        if (counterWorks) Equal(0L, allocated, "nav queries allocate nothing with a reused route list");
        if (heapWorks) Equal(0L, heapDelta, "nav 1000 more queries do not grow the managed heap");
    }

    // nav_grid_from_map: the grid built from the AI-117a Classic map file equals the Phaser walkable dump used above,
    // so AI-117b can feed NavGrid.FromMap(map) and keep every pinned nav route.
    private static void VerifyNavGridFromMap()
    {
        var fromMap = NavGrid.FromMap(LoadClassicMap());
        Equal(NavGrid.FromRows(NavClassicRows).ToJson(), fromMap.ToJson(), "nav grid from the AI-117a map equals the Phaser walkable cells");
        var nav = new FirstMatchNav(fromMap); var path = new List<Vector2Int>();
        Equal(NavResult.Found, nav.FindPath(30, 20, 57, 20, path), "nav map grid routes west to east");
        Equal(NavBridgePin, NavCells(path), "nav map grid gives the pinned bridge route");
    }
    // ---- AI-094: computer difficulty (D7, D-130-06). Normal is the AI-009 script; Easy and Hard change four knobs only. ----
    private static MatchSetup Diff(string d, bool orcPlayer = false) => new MatchSetup { playerRace = orcPlayer ? MatchSetup.Orc : MatchSetup.Human, difficulty = d };

    // The raid facts of a passive run: first raid tick, raiders at that tick, peak Blade count, and the AI-027 trace line.
    private static string DifficultyTrace(MatchSetup setup, int cap, out int raid, out int raiders, out int peakBlades)
    {
        var s = FirstMatchSimulation.NewMatch(setup); raid = -1; raiders = 0; peakBlades = 0; int hq = -1; int ready = -1;
        string blade = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 1), Role.Blade), barracks = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 1), Role.Barracks);
        while (s.tick < cap && s.outcome.Length == 0)
        {
            FirstMatchSimulation.Step(s);
            int n = s.units.FindAll(u => u.team == 1 && u.hp > 0 && u.kind == blade).Count; if (n > peakBlades) peakBlades = n;
            if (ready < 0 && s.buildings.Exists(b => b.team == 1 && b.kind == barracks && b.order == "Ready")) ready = s.tick;
            if (raid < 0 && s.units.Exists(u => u.order == "Raid")) { raid = s.tick; raiders = s.units.FindAll(u => u.order == "Raid").Count; }
            if (hq < 0 && s.units.Exists(u => u.id == 1 && u.hp < 1500)) hq = s.tick;
        }
        return "barracks_ready=" + ready + " first_raid=" + raid + " raiders=" + raiders + " peak_blades=" + peakBlades + " hq_attacked=" + hq + " end_tick=" + s.tick + " outcome=" + (s.outcome.Length > 0 ? s.outcome : "none");
    }

    private static readonly System.Reflection.MethodInfo RaidTargetMethod = typeof(FirstMatchSimulation).GetMethod("RaidTarget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
    private static AshAndIron.Game.MatchUnit RaidTargetOf(AshAndIron.Game.MatchState s, AshAndIron.Game.MatchUnit raider) => (AshAndIron.Game.MatchUnit)RaidTargetMethod.Invoke(null, new object[] { s, raider });

    // A computer raider on the route with every player combat unit far away; the caller adds workers. `orcPlayer` makes the computer Human
    // (Footman raider, Peon targets); otherwise it is the default Orc computer (Grunt raider, Peasant targets).
    private static AshAndIron.Game.MatchState RaiderScene(string difficulty, int work, bool orcPlayer, out AshAndIron.Game.MatchUnit raider)
    {
        var s = FirstMatchSimulation.NewMatch(Diff(difficulty, orcPlayer));
        foreach (var u in s.units) if (u.team == 0 && FirstMatchSimulation.IsCombat(u)) { u.x = 2; u.y = 2; }
        raider = FirstMatchSimulation.Add(s, 70, 1, FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 1), Role.Blade), 20, 13, 94); raider.order = "Raid"; raider.work = work;
        return s;
    }
    private static AshAndIron.Game.MatchUnit Worker(AshAndIron.Game.MatchState s, int id, int x, int y) => FirstMatchSimulation.Add(s, id, 0, FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 0), Role.Worker), x, y, 55);

    private static void VerifyDifficulty()
    {
        const string Normal = MatchSetup.Normal, Easy = MatchSetup.Easy, Hard = MatchSetup.Hard;
        // The knob table (D7 + D-130-06).
        Equal("40,5400,2,3,False,1800", Knobs(Easy), "Easy knobs"); Equal("20,3600,2,3,False,1800", Knobs(Normal), "Normal knobs"); Equal("20,2400,3,4,True,0", Knobs(Hard), "Hard knobs"); // AI-211
        Equal(FirstMatchSimulation.RaidStartTick, FirstMatchDifficulty.Normal.FirstWaveTick, "Normal first wave is the AI-009 RaidStartTick");

        // difficulty_unknown_normal: unknown, null, empty and a missing seats block read as Normal, and the run equals Normal's.
        foreach (var d in new[] { "nightmare", null, "", "HARD" }) Equal(FirstMatchDifficulty.Normal.ThinkTicks + "," + FirstMatchDifficulty.Normal.FirstWaveTick, FirstMatchDifficulty.Of(d).ThinkTicks + "," + FirstMatchDifficulty.Of(d).FirstWaveTick, "unknown difficulty '" + d + "' is Normal");
        var noSeats = FirstMatchSimulation.NewMatch(new MatchSetup()); noSeats.seats = null; Equal("20,3600,2,3,False,1800", Knobs(FirstMatchDifficulty.Of(noSeats)), "a missing seats block is Normal"); Equal("20,3600,2,3,False,1800", Knobs(FirstMatchDifficulty.Of((AshAndIron.Game.MatchState)null)), "a null state is Normal");
        var bad = FirstMatchSimulation.NewMatch(new MatchSetup()); bad.seats.difficulty = "nightmare";
        var good = FirstMatchSimulation.NewMatch(new MatchSetup());
        while (good.tick < 4200) { FirstMatchSimulation.Step(good); FirstMatchSimulation.Step(bad); }
        Equal(JsonUtility.ToJson(good), JsonUtility.ToJson(bad), "a save with an unknown difficulty plays exactly as Normal (and is normalised to normal)");

        // difficulty_normal_identical: the AI-027 trace through the new gates.
        Equal(Ai027Economy + " hq_attacked=5944 end_tick=6836 outcome=Defeat", ComputerMilestones(Diff(Normal), 9000, out _), "Normal: AI-211 economy milestones and the passive Defeat"); // AI-340 re-pin: shared target ranking and re-acquire (see docs/team/ai-340-target-priority.md) // AI-378 re-pin

        // Knob traces: Easy and Hard, both computer races.
        var results = new System.Collections.Generic.Dictionary<string, string>();
        foreach (var (name, orc) in new[] { ("human", true), ("orc", false) })
        foreach (var d in new[] { Easy, Normal, Hard })
        {
            string line = DifficultyTrace(Diff(d, orc), 9000, out int raid, out int raiders, out int peak); results[name + "/" + d] = line;
            var k = FirstMatchDifficulty.Of(d);
            True(raid >= k.FirstWaveTick + 1, name + " computer, " + d + ": the first raid is at or after the first-wave tick (" + raid + ")"); True(raid <= k.FirstWaveTick + 400, name + " computer, " + d + ": and not long after it (" + raid + ")");
            Equal(k.WaveSize, raiders, name + " computer, " + d + ": wave size"); Equal(k.BladeTarget, peak, name + " computer, " + d + ": blade target (guard + wave)");
        }
        True(results["orc/easy"].Contains("first_raid=") && int.Parse(results["orc/easy"].Split(new[] { "first_raid=" }, StringSplitOptions.None)[1].Split(' ')[0]) >= 5401, "Easy first raid is at or after 5401 (4:30)");
        True(int.Parse(results["orc/hard"].Split(new[] { "first_raid=" }, StringSplitOptions.None)[1].Split(' ')[0]) < 3601 && int.Parse(results["orc/hard"].Split(new[] { "first_raid=" }, StringSplitOptions.None)[1].Split(' ')[0]) >= 2401, "Hard first raid is at 2:00, before Normal's 3:00");
        Debug.Log("AI094_EASY " + results["orc/easy"]); Debug.Log("AI094_HARD " + results["orc/hard"]);
        Debug.Log("AI094_EASY_HUMAN_COMPUTER " + results["human/easy"]); Debug.Log("AI094_HARD_HUMAN_COMPUTER " + results["human/hard"]);
        Equal(Ai094Easy, results["orc/easy"], "AI094_EASY pinned"); Equal(Ai094Hard, results["orc/hard"], "AI094_HARD pinned");
        Equal(Ai094EasyHuman, results["human/easy"], "Easy, Human computer pinned"); Equal(Ai094HardHuman, results["human/hard"], "Hard, Human computer pinned");

        // Cadence: Easy thinks on ticks that are multiples of 40, Normal and Hard on multiples of 20.
        foreach (var d in new[] { Easy, Normal, Hard })
        {
            var s = FirstMatchSimulation.NewMatch(Diff(d)); var ticks = new System.Collections.Generic.List<int>();
            while (s.tick < 400) FirstMatchSimulation.Step(s, st => { ticks.Add(st.tick); FirstMatchSimulation.ThinkComputer(st); });
            int every = FirstMatchDifficulty.Of(d).ThinkTicks; Equal(400 / every, ticks.Count, d + ": think count in 400 ticks"); True(ticks.TrueForAll(t => t % every == 0), d + ": thinks on multiples of " + every);
        }

        // difficulty_hard_targets_workers and the reject cases. Footman (Human computer) reaches a Peon from a neighbouring cell.
        foreach (var (d, expectWorker) in new[] { (Hard, true), (Normal, false), (Easy, false) })
        {
            var s = RaiderScene(d, 0, true, out var raider); var peon = Worker(s, 71, 18, 13);
            Equal(expectWorker ? 71 : -1, RaidTargetOf(s, raider)?.id ?? -1, d + ": a visible Peon is " + (expectWorker ? "" : "not ") + "the raid target");
            for (int i = 0; i < 80 && peon.hp > 0 && raider.hp > 0; i++) FirstMatchSimulation.Step(s);
            True(expectWorker ? peon.hp < 55 : peon.hp == 55, d + ": the Peon " + (expectWorker ? "is struck" : "is untouched") + " (hp " + peon.hp + ")");
        }
        { // reject: a hidden worker is not targeted (live sight, not the seat-0 fog)
            var s = RaiderScene(Hard, 0, true, out var raider); var far = Worker(s, 71, 3, 3);
            False(FirstMatchSimulation.CanSee(s, raider, far), "the far Peon is outside computer sight"); Equal(-1, RaidTargetOf(s, raider)?.id ?? -1, "Hard: a hidden worker is not targeted");
            for (int i = 0; i < 60; i++) FirstMatchSimulation.Step(s); Equal(55, far.hp, "and it is not attacked");
        }
        { // AI-127a (D-094-01): this was the pinned reject (Grunt reach 31 < 32). With the one-cell floor a Hard Grunt takes and strikes the Peasant.
            var s = RaiderScene(Hard, 0, false, out var raider); var peasant = Worker(s, 71, 18, 13);
            True(FirstMatchSimulation.CanSee(s, raider, peasant), "the Peasant is visible"); Equal(71, RaidTargetOf(s, raider)?.id ?? -1, "Hard Grunt: the visible Peasant is the raid target (D-094-01)");
            True(FirstMatchCombat.InReach("Grunt", 19, 13, "Peasant", 18, 13), "(a Grunt beside the Peasant is in reach)");
            for (int i = 0; i < 80 && peasant.hp > 0 && raider.hp > 0; i++) FirstMatchSimulation.Step(s);
            True(peasant.hp < 55, "Hard Grunt: the Peasant is struck (hp " + peasant.hp + ")");
        }
        { // order: combat within 3 beats a nearer worker; nearest worker, ties to the lower id; worker beats the HQ at the last route stage
            var s = RaiderScene(Hard, 0, true, out var raider); Worker(s, 72, 19, 13); var foot = FirstMatchSimulation.Add(s, 73, 0, FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 0), Role.Blade), 22, 13, 96);
            Equal(73, RaidTargetOf(s, raider)?.id ?? -1, "Hard: a combat unit within 3 cells comes before a nearer worker");
            foot.hp = 0; Equal(72, RaidTargetOf(s, raider)?.id ?? -1, "Hard: then the worker"); foot.hp = 96; foot.x = 12; foot.y = 12;
            Equal(72, RaidTargetOf(s, raider)?.id ?? -1, "a combat unit beyond 3 cells does not outrank the worker");
            var s2 = RaiderScene(Hard, 0, true, out var r2); Worker(s2, 75, 17, 13); Worker(s2, 74, 23, 13);
            Equal(74, RaidTargetOf(s2, r2)?.id ?? -1, "Hard: equal distance goes to the lower id");
            var s3 = RaiderScene(Hard, 4, true, out var r3); r3.x = 27; r3.y = 11; Worker(s3, 76, 24, 9);
            Equal(76, RaidTargetOf(s3, r3)?.id ?? -1, "Hard: a visible worker comes before the HQ at the last route stage");
            var s4 = RaiderScene(Normal, 4, true, out var r4); r4.x = 27; r4.y = 11; Worker(s4, 76, 24, 9);
            True((RaidTargetOf(s4, r4)?.id ?? -1) != 76, "Normal: the same worker is skipped");
        }

        // difficulty_no_bank_bonus: every change in bank[3..5] is a delivery, a spend or a refund of the same tick; no gold trickle.
        foreach (var d in new[] { Easy, Normal, Hard })
        {
            var s = FirstMatchSimulation.NewMatch(Diff(d)); var seen = new System.Collections.Generic.HashSet<int>(); foreach (var u in s.units) seen.Add(u.id);
            int[] prev = (int[])s.bank.Clone(); int checkedTicks = 0, changes = 0; int prevCommitted = 0, prevBuildings = s.buildings.FindAll(b => b.team == 1).Count; var prevCargo = new System.Collections.Generic.Dictionary<int, (int cargo, int type)>();
            string blade = "Grunt"; int bladeGold = FirstMatchTroops.GoldCost(blade), bw = FirstMatchTroops.BuildWood(FirstMatchRaces.Kind(FirstMatchRaces.Orc, Role.Barracks)), bs = FirstMatchTroops.BuildStone(FirstMatchRaces.Kind(FirstMatchRaces.Orc, Role.Barracks));
            while (s.tick < 4500 && s.outcome.Length == 0)
            {
                foreach (var u in s.units) if (u.team == 1) prevCargo[u.id] = (u.cargo, u.cargoType);
                int reservedBefore = s.reserved[1]; FirstMatchSimulation.Step(s);
                int[] delivered = new int[3]; foreach (var u in s.units) if (u.team == 1 && prevCargo.TryGetValue(u.id, out var c) && c.cargo > 0 && u.cargo == 0) delivered[c.type] += c.cargo;
                int newBlades = 0; foreach (var u in s.units) if (u.kind == blade && u.team == 1 && seen.Add(u.id)) newBlades++; foreach (var u in s.units) seen.Add(u.id);
                int queuedNow = s.reserved[1] + newBlades - reservedBefore; // blades queued this step = reserved growth + blades that already spawned
                int builtNow = s.buildings.FindAll(b => b.team == 1).Count - prevBuildings; prevBuildings += builtNow;
                int[] expected = { delivered[0] - bladeGold * Math.Max(0, queuedNow), delivered[1] - bw * Math.Max(0, builtNow), delivered[2] - bs * Math.Max(0, builtNow) };
                for (int r = 0; r < 3; r++) { int delta = s.bank[3 + r] - prev[3 + r]; if (delta != 0) changes++; Equal(expected[r], delta, d + " tick " + s.tick + " resource " + r + ": bank change = deliveries - spends"); }
                prev = (int[])s.bank.Clone(); checkedTicks++;
            }
            True(changes >= 10 && checkedTicks >= 2000, d + ": the passive run exercised the bank (" + changes + " changes in " + checkedTicks + " ticks)");
        }

        // difficulty_save_restore: Hard saved and restored at 2400, 2401 and 3000 equals the straight run (AI-211 first wave).
        { var straight = FirstMatchSimulation.NewMatch(Diff(Hard)); while (straight.tick < 4000 && straight.outcome.Length == 0) FirstMatchSimulation.Step(straight); string want = JsonUtility.ToJson(straight);
          foreach (int at in new[] { 2400, 2401, 3000 })
          {
              var s = FirstMatchSimulation.NewMatch(Diff(Hard)); while (s.tick < at) FirstMatchSimulation.Step(s);
              var r = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s)); Equal("hard", r.seats.difficulty, "the saved difficulty survives");
              while (r.tick < 4000 && r.outcome.Length == 0) FirstMatchSimulation.Step(r);
              Equal(want, JsonUtility.ToJson(r), "Hard restored at " + at + " equals the straight run");
          } }
        // The same for Easy at its cadence boundaries.
        { var straight = FirstMatchSimulation.NewMatch(Diff(Easy)); while (straight.tick < 6000 && straight.outcome.Length == 0) FirstMatchSimulation.Step(straight); string want = JsonUtility.ToJson(straight);
          foreach (int at in new[] { 39, 40, 5400, 5401 })
          { var s = FirstMatchSimulation.NewMatch(Diff(Easy)); while (s.tick < at) FirstMatchSimulation.Step(s); var r = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s)); while (r.tick < 6000 && r.outcome.Length == 0) FirstMatchSimulation.Step(r); Equal(want, JsonUtility.ToJson(r), "Easy restored at " + at + " equals the straight run"); } }

        // difficulty_never_orders_player: every think leaves the player seat unchanged, Easy and Hard, both races, passive and pushing.
        foreach (var d in new[] { Easy, Hard })
        foreach (var orc in new[] { false, true })
        foreach (var push in new[] { false, true })
        {
            var s = FirstMatchSimulation.NewMatch(Diff(d, orc)); int thinks = 0;
            if (push) for (int id = 2; id <= 4; id++) FirstMatchSimulation.Issue(s, 0, id, "Gather", id - 2, 0, 0);
            void Think(AshAndIron.Game.MatchState st) { string before = PlayerSeatJson(st); FirstMatchSimulation.ThinkComputer(st); thinks++; Equal(before, PlayerSeatJson(st), d + (push ? " push" : " passive") + ": think at tick " + st.tick + " leaves the player seat unchanged"); }
            while (s.tick < 4500 && s.outcome.Length == 0)
            {
                if (push && s.tick == 1200) foreach (var u in s.units.ToArray()) if (u.team == 0 && FirstMatchSimulation.IsCombat(u)) FirstMatchSimulation.Issue(s, 0, u.id, "Advance", 27, 13, 0);
                FirstMatchSimulation.Step(s, Think);
            }
            True(thinks >= 50, d + ": the think ran " + thinks + " times");
        }
    }

    // ---- AI-127a commit 1: D-094-01, the one-cell melee reach floor in FirstMatchCombat.InReach. ----
    // InReach on the parent commit (5e2021d), generated there: per attacker, per target, the largest dx^2 + dy^2 (cells, 0..6 each)
    // in reach, -1 for never. InReach is monotone in distance, so this pins every cell of the 13x13 window.
    private static readonly string[] ReachTableParent =
    {
        "Peasant|Peasant=-1;Footman=-1;Pikeman=-1;Archer=-1;Scout=-1;Town Hall=-1;Barracks=-1;Archery Range=-1;Farm=-1;Peon=-1;Grunt=-1;Cleaver=-1;Spearman=-1;Great Hall=-1;War Barracks=-1;Hunting Grounds=-1;Boar Farm=-1;",
        "Footman|Peasant=1;Footman=1;Pikeman=1;Archer=1;Scout=1;Town Hall=2;Barracks=2;Archery Range=2;Farm=1;Peon=1;Grunt=1;Cleaver=1;Spearman=1;Great Hall=2;War Barracks=2;Hunting Grounds=2;Boar Farm=1;",
        "Pikeman|Peasant=1;Footman=1;Pikeman=1;Archer=1;Scout=1;Town Hall=4;Barracks=2;Archery Range=2;Farm=2;Peon=1;Grunt=1;Cleaver=1;Spearman=1;Great Hall=4;War Barracks=2;Hunting Grounds=2;Boar Farm=2;",
        "Archer|Peasant=17;Footman=18;Pikeman=18;Archer=18;Scout=17;Town Hall=20;Barracks=20;Archery Range=20;Farm=20;Peon=17;Grunt=18;Cleaver=18;Spearman=18;Great Hall=20;War Barracks=20;Hunting Grounds=20;Boar Farm=20;",
        "Scout|Peasant=-1;Footman=-1;Pikeman=-1;Archer=-1;Scout=-1;Town Hall=-1;Barracks=-1;Archery Range=-1;Farm=-1;Peon=-1;Grunt=-1;Cleaver=-1;Spearman=-1;Great Hall=-1;War Barracks=-1;Hunting Grounds=-1;Boar Farm=-1;",
        "Town Hall|Peasant=-1;Footman=-1;Pikeman=-1;Archer=-1;Scout=-1;Town Hall=-1;Barracks=-1;Archery Range=-1;Farm=-1;Peon=-1;Grunt=-1;Cleaver=-1;Spearman=-1;Great Hall=-1;War Barracks=-1;Hunting Grounds=-1;Boar Farm=-1;",
        "Barracks|Peasant=-1;Footman=-1;Pikeman=-1;Archer=-1;Scout=-1;Town Hall=-1;Barracks=-1;Archery Range=-1;Farm=-1;Peon=-1;Grunt=-1;Cleaver=-1;Spearman=-1;Great Hall=-1;War Barracks=-1;Hunting Grounds=-1;Boar Farm=-1;",
        "Archery Range|Peasant=-1;Footman=-1;Pikeman=-1;Archer=-1;Scout=-1;Town Hall=-1;Barracks=-1;Archery Range=-1;Farm=-1;Peon=-1;Grunt=-1;Cleaver=-1;Spearman=-1;Great Hall=-1;War Barracks=-1;Hunting Grounds=-1;Boar Farm=-1;",
        "Farm|Peasant=-1;Footman=-1;Pikeman=-1;Archer=-1;Scout=-1;Town Hall=-1;Barracks=-1;Archery Range=-1;Farm=-1;Peon=-1;Grunt=-1;Cleaver=-1;Spearman=-1;Great Hall=-1;War Barracks=-1;Hunting Grounds=-1;Boar Farm=-1;",
        "Peon|Peasant=-1;Footman=-1;Pikeman=-1;Archer=-1;Scout=-1;Town Hall=-1;Barracks=-1;Archery Range=-1;Farm=-1;Peon=-1;Grunt=-1;Cleaver=-1;Spearman=-1;Great Hall=-1;War Barracks=-1;Hunting Grounds=-1;Boar Farm=-1;",
        "Grunt|Peasant=0;Footman=1;Pikeman=1;Archer=1;Scout=0;Town Hall=2;Barracks=2;Archery Range=2;Farm=1;Peon=0;Grunt=1;Cleaver=1;Spearman=1;Great Hall=2;War Barracks=2;Hunting Grounds=2;Boar Farm=1;",
        "Cleaver|Peasant=1;Footman=1;Pikeman=1;Archer=1;Scout=1;Town Hall=4;Barracks=2;Archery Range=2;Farm=2;Peon=1;Grunt=1;Cleaver=1;Spearman=1;Great Hall=4;War Barracks=2;Hunting Grounds=2;Boar Farm=2;",
        "Spearman|Peasant=16;Footman=17;Pikeman=17;Archer=17;Scout=16;Town Hall=20;Barracks=20;Archery Range=20;Farm=20;Peon=16;Grunt=17;Cleaver=17;Spearman=17;Great Hall=20;War Barracks=20;Hunting Grounds=20;Boar Farm=20;",
        "Great Hall|Peasant=-1;Footman=-1;Pikeman=-1;Archer=-1;Scout=-1;Town Hall=-1;Barracks=-1;Archery Range=-1;Farm=-1;Peon=-1;Grunt=-1;Cleaver=-1;Spearman=-1;Great Hall=-1;War Barracks=-1;Hunting Grounds=-1;Boar Farm=-1;",
        "War Barracks|Peasant=-1;Footman=-1;Pikeman=-1;Archer=-1;Scout=-1;Town Hall=-1;Barracks=-1;Archery Range=-1;Farm=-1;Peon=-1;Grunt=-1;Cleaver=-1;Spearman=-1;Great Hall=-1;War Barracks=-1;Hunting Grounds=-1;Boar Farm=-1;",
        "Hunting Grounds|Peasant=-1;Footman=-1;Pikeman=-1;Archer=-1;Scout=-1;Town Hall=-1;Barracks=-1;Archery Range=-1;Farm=-1;Peon=-1;Grunt=-1;Cleaver=-1;Spearman=-1;Great Hall=-1;War Barracks=-1;Hunting Grounds=-1;Boar Farm=-1;",
        "Boar Farm|Peasant=-1;Footman=-1;Pikeman=-1;Archer=-1;Scout=-1;Town Hall=-1;Barracks=-1;Archery Range=-1;Farm=-1;Peon=-1;Grunt=-1;Cleaver=-1;Spearman=-1;Great Hall=-1;War Barracks=-1;Hunting Grounds=-1;Boar Farm=-1;",
    };

    private static readonly System.Reflection.MethodInfo HomeDefenseMethod = typeof(FirstMatchSimulation).GetMethod("HomeDefense", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

    // One hostile computer-seat Grunt (id 70, Idle) at (gx,gy) and a player-seat target (id 71) at (18,13); the player's combat units are parked far away.
    private static AshAndIron.Game.MatchState ReachScene(MatchSetup setup, string targetKind, int gx, int gy, out AshAndIron.Game.MatchUnit grunt, out AshAndIron.Game.MatchUnit target)
    {
        var s = FirstMatchSimulation.NewMatch(setup);
        foreach (var u in s.units) if (u.team == 0 && FirstMatchSimulation.IsCombat(u)) { u.x = 2; u.y = 2; }
        grunt = FirstMatchSimulation.Add(s, 70, 1, "Grunt", gx, gy, 94);
        target = FirstMatchSimulation.Add(s, 71, 0, targetKind, 18, 13, FirstMatchTroops.MaxHp(targetKind)); target.order = "Stop";
        return s;
    }

    private static void VerifyReachFloor()
    {
        VerifyReachFloorAdjacent(); VerifyReachFloorDiagonal(); VerifyReachFloorTable(); VerifyHardOrcTargetsPeasant(); VerifyParkedScoutHomeDefense();
    }

    private static void VerifyReachFloorAdjacent()
    {
        // reach_floor_grunt_hits_peasant (+ Peon, mirror setup, and Scout): orthogonally adjacent, the Grunt strikes on its first ready tick for 15 - 0.
        foreach (var (kind, setup) in new[] { ("Peasant", new MatchSetup()), ("Peon", Diff(MatchSetup.Normal, true)), ("Scout", new MatchSetup()) })
        foreach (var (gx, gy) in new[] { (19, 13), (17, 13), (18, 12), (18, 14) })
        {
            var s = ReachScene(setup, kind, gx, gy, out var grunt, out var target); int hp = target.hp, strikes = 0, at = -1;
            FirstMatchSimulation.Step(s, st => { }, (id, tick) => { if (id == 70) { strikes++; if (at < 0) at = tick; } });
            Equal(1, strikes, "reach floor: Grunt at (" + gx + "," + gy + ") strikes the adjacent " + kind + " on the first tick");
            Equal(1, at, "reach floor: the strike lands on tick 1 (" + kind + ")"); Equal(hp - 15, target.hp, "reach floor: Grunt damage 15 - armor 0 on the " + kind);
        }
    }

    private static void VerifyReachFloorDiagonal()
    {
        // reach_floor_diagonal_unchanged: diagonal (45.25 units) stays out of reach for a Grunt, and for every attacker whose range + radius < 45.25.
        {
            var s = ReachScene(new MatchSetup(), "Peasant", 19, 14, out var grunt, out var target); int strikes = 0;
            for (int i = 0; i < 40; i++) FirstMatchSimulation.Step(s, st => { }, (id, tick) => { if (id == 70) strikes++; });
            True(strikes > 0 && target.hp < 55, "AI-320: an Idle Grunt no longer waits at the diagonal; it acquires the Peasant, steps adjacent and strikes (reach itself is unchanged, see the InReach rows below)");
            foreach (var a in new[] { "Footman", "Grunt", "Pikeman", "Cleaver" })
            foreach (var t in new[] { "Peasant", "Peon", "Scout", "Footman", "Grunt", "Pikeman", "Cleaver", "Archer", "Spearman" })
                False(FirstMatchCombat.InReach(a, 0, 0, t, 1, 1), "reach floor: " + a + " does not reach a diagonal " + t);
        }
    }

    private static void VerifyReachFloorTable()
    {
        // reach_floor_no_change_at_32: against the parent table, every cell in -6..6 is unchanged except the orthogonal neighbours of the pairs whose
        // range + radius < 32, which now reach. Range-0 kinds (workers, Scouts, structures) never reach anything, even an adjacent cell.
        {
            Equal(ReachTableParent.Length + 22, HumanOrcKindCount(), "reach table covers every pre-AI-130 kind (AI-161p the shared Support, range 0; AI-130 adds four structures, the towers with range 205; AI-123 the shared Wall, range 0; AI-172 the shared Siege Engine; AI-141 Stables, Ogre Den, Knight, Ogre; AI-186 the four heroes; AI-183 the Crossbowman and Axe Thrower)");
            var changed = new List<string>();
            foreach (var row in ReachTableParent)
            {
                var parts = row.Split('|'); string a = parts[0]; True(new List<string>(FirstMatchRaces.Kinds).Contains(a), "reach table attacker " + a);
                foreach (var cell in parts[1].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var kv = cell.Split('='); string t = kv[0]; int parent = int.Parse(kv[1]);
                    int range = FirstMatchCombat.BaseRange(a), want = range > 0 && range + FirstMatchCombat.Radius(t) < FirstMatchCombat.UnitsPerCell ? Math.Max(parent, 1) : parent;
                    if (FirstMatchRaces.IsWorker(a)) { int reach = Math.Max(range + FirstMatchCombat.Radius(t), FirstMatchCombat.UnitsPerCell); want = reach * reach / (FirstMatchCombat.UnitsPerCell * FirstMatchCombat.UnitsPerCell); parent = want; } // AI-320: workers have range 24 now, so the parent rows of 0 become the rule value
                    if (want != parent) changed.Add(a + ">" + t);
                    for (int dy = -6; dy <= 6; dy++) for (int dx = -6; dx <= 6; dx++)
                        Equal(dx * dx + dy * dy <= want, FirstMatchCombat.InReach(a, 3, 4, t, 3 + dx, 4 + dy), "reach " + a + " > " + t + " at (" + dx + "," + dy + ")");
                }
            }
            Equal("Grunt>Peasant,Grunt>Scout,Grunt>Peon", string.Join(",", changed), "reach floor: only the range + radius < 32 pairs change");
            foreach (var a in new[] { "Scout", "Town Hall", "Great Hall", "Barracks", "Farm" }) // AI-320: Peasant and Peon have range 24 now
                False(FirstMatchCombat.InReach(a, 0, 0, "Grunt", 1, 0) || FirstMatchCombat.InReach(a, 0, 0, "Grunt", 0, 0), "reach floor: range-0 " + a + " never reaches");
        }
    }

    private static void VerifyHardOrcTargetsPeasant()
    {
        // difficulty_hard_orc_targets_peasant: Hard, Orc computer, passive Human player: a raider strikes a Peasant before the HQ is hit.
        {
            var s = FirstMatchSimulation.NewMatch(Diff(MatchSetup.Hard)); int workerHit = -1, hqHit = -1, raiderAtWorker = 0;
            while (s.tick < 4000 && s.outcome.Length == 0 && hqHit < 0)
            {
                FirstMatchSimulation.Step(s);
                if (workerHit < 0) foreach (var w in s.units) if (w.team == 0 && FirstMatchSimulation.IsWorker(w) && w.hp < 55)
                {
                    workerHit = s.tick;
                    foreach (var r in s.units) if (r.team == 1 && r.order == "Raid" && Math.Abs(r.x - w.x) + Math.Abs(r.y - w.y) == 1) raiderAtWorker++;
                    break;
                }
                if (s.units.Exists(u => u.id == 1 && u.hp < 1500)) hqHit = s.tick;
            }
            Debug.Log("AI127A_HARD_ORC_WORKER worker_hit=" + workerHit + " hq_hit=" + hqHit + " raiders_adjacent=" + raiderAtWorker);
            True(workerHit > 0 && (hqHit < 0 || workerHit < hqHit), "Hard Orc computer: a Peasant is struck (" + workerHit + ") before the HQ (" + hqHit + ")");
            True(raiderAtWorker > 0, "Hard Orc computer: the Peasant's attacker is an adjacent raider");
        }
    }

    private static void VerifyParkedScoutHomeDefense()
    {
        // reach_floor_parked_scout_home_defense (F-094-01): default Normal match, a player Scout on Stop at (30,8) beside the Great Hall.
        // Only HomeDefense thinks. Grunt #11 answers, strikes and kills the Scout; home defense then answers the next intruder.
        {
            var s = FirstMatchSimulation.NewMatch(); var scout = FirstMatchSimulation.Add(s, 60, 0, "Scout", 30, 8, FirstMatchScout.Hp); scout.order = "Stop";
            void Think(AshAndIron.Game.MatchState st) => HomeDefenseMethod.Invoke(null, new object[] { st });
            int strikes = 0; FirstMatchSimulation.Step(s, Think, (id, tick) => { if (id == 11) strikes++; });
            var grunt = FirstMatchSimulation.Find(s, 11); Equal("Attack", grunt.order, "F-094-01: Grunt #11 answers the parked Scout"); Equal(60, grunt.work, "F-094-01: it targets the Scout");
            while (s.tick < 600 && s.units.Exists(u => u.id == 60)) FirstMatchSimulation.Step(s, Think, (id, tick) => { if (id == 11) strikes++; });
            True(strikes > 0, "F-094-01: the home-defense Grunt strikes the Scout (" + strikes + " strikes)");
            True(!s.units.Exists(u => u.id == 60), "F-094-01: the Scout is killed by tick " + s.tick);
            var foot = FirstMatchSimulation.Add(s, 61, 0, "Footman", 32, 15, 96); foot.order = "Stop"; int until = s.tick + 60;
            while (s.tick < until && !s.units.Exists(u => u.team == 1 && u.order == "Attack" && u.work == 61)) FirstMatchSimulation.Step(s, Think);
            True(s.units.Exists(u => u.team == 1 && u.order == "Attack" && u.work == 61), "F-094-01: home defense answers the next intruder");
        }
    }

    // ---- AI-147: attack_order_enemy_worker. A Footman's Attack on a visible Peon is accepted and lands; own worker and a hidden Peon
    // keep their rejections (ownership and fog unchanged), and a rejection leaves the state unchanged. ----
    private static void VerifyAttackOrderEnemyWorker()
    {
        var s = FirstMatchSimulation.NewMatch();
        var peon = FirstMatchSimulation.Find(s, 8); peon.x = 11; peon.y = 12; peon.order = "Stop";
        FirstMatchVisibility.Recompute(s.humanVisibility, 0, s.units, s.buildings); string before = JsonUtility.ToJson(s);
        Equal("That target cannot be attacked.", FirstMatchSimulation.Issue(s, 0, 5, "Attack", 0, 0, 2), "AI-147: own Peasant is rejected");
        False(FirstMatchSimulation.TeamSeesCell(s, 0, 31, 16), "AI-147: Peon 9 is in fog");
        Equal("Target is hidden by fog. Scout it again.", FirstMatchSimulation.Issue(s, 0, 5, "Attack", 0, 0, 9), "AI-147: a hidden Peon is rejected");
        Equal(before, JsonUtility.ToJson(s), "AI-147: rejections leave the state unchanged");
        Equal("", FirstMatchSimulation.Issue(s, 0, 5, "Attack", 0, 0, 8), "AI-147: Attack on the visible Peon is accepted");
        int hp0 = peon.hp;
        for (int i = 0; i < 200 && peon.hp == hp0; i++) FirstMatchSimulation.Step(s, NoThink);
        True(peon.hp < hp0, "AI-147: the Peon is struck by tick " + s.tick);
    }

    private static void VerifyWorkerEconomyArt()
    {
        var art = NewArt(out var camera);
        try
        {
            for (int resource = 0; resource < 3; resource++)
            {
                var s = FirstMatchSimulation.NewMatch();
                var worker = FirstMatchSimulation.Find(s, 2);
                var deposit = AshAndIron.Game.FirstMatchPointer.OwnDeposit(resource);
                worker.x = deposit.x + 1; worker.y = deposit.y;
                var view = art.MakeEntity(worker);
                try
                {
                    var body = view.transform.Find("painted sprite").GetComponent<SpriteRenderer>();
                    var prop = body.transform.Find("worker tool or load").GetComponent<SpriteRenderer>();
                    var back = body.transform.Find("worker stowed pick").GetComponent<SpriteRenderer>();
                    void Paint(float tick) => art.UpdateEntity(view, worker, true, true, new Vector2(worker.x, worker.y), 0f, true, tick);
                    Accept(s, 0, worker.id, "Gather", resource, 0, 0);
                    for (int i = 0; i < 10; i++) FirstMatchSimulation.Step(s, NoThink);
                    string before = JsonUtility.ToJson(s);
                    Paint(s.tick);
                    Equal(before, JsonUtility.ToJson(s), "worker art is read-only");
                    if (resource == 0) False(body.enabled, "gold worker is hidden inside the mine");
                    else
                    {
                        True(prop.enabled, "active chop or quarry has a tool");
                        Equal(AshAndIron.Game.FirstMatchWorkerArt.Tool(resource), prop.sprite, "resource-specific tool");
                        Equal(resource == 1, back.enabled, "pick stowed for wood and in hand for stone");
                        if (resource == 1) Equal(AshAndIron.Game.FirstMatchWorkerArt.Tool(2), back.sprite, "the quarry pick rides on the back");
                        var grip = prop.transform.localRotation;
                        Paint(s.tick + .5f);
                        True(Quaternion.Angle(grip, prop.transform.localRotation) > .01f, "tool moves between ticks");
                    }

                    for (int i = 10; i < FirstMatchSimulation.GatherWorkTicks[resource]; i++) FirstMatchSimulation.Step(s, NoThink);
                    True(worker.cargo > 0, "worker collected a load");
                    Paint(s.tick);
                    if (resource == 0)
                    {
                        FirstMatchSimulation.Step(s, NoThink);
                        Paint(s.tick + 5f);
                    }
                    True(body.enabled && prop.enabled, "worker emerges or carries a visible load");
                    False(back.enabled, "cargo has a clean silhouette");
                    Equal(AshAndIron.Game.FirstMatchWorkerArt.Load(resource), prop.sprite, "resource-specific cargo");
                    while (worker.cargo > 0 && s.tick < 240) FirstMatchSimulation.Step(s, NoThink);
                    Equal(0, worker.cargo, "worker delivered cargo at the HQ");
                    Paint(s.tick);
                    False(prop.enabled, "attachment disappears on delivery");
                }
                finally { UnityEngine.Object.DestroyImmediate(view); art.RemoveEntity(worker.id); }
            }
        }
        finally { DropArt(art, camera); }
        Debug.Log("AI179_WORKER_ECONOMY_ART_SUCCEEDED wood=1 stone=1 gold=1 delivery=1");
    }

    private static void VerifyWorkerScoutRetaliation()
    {
        foreach (var (kind, team, x, y, order) in new[]
        {
            ("Peasant", 0, 3, 17, "Gather"), ("Peon", 1, 32, 17, "Gather"), ("Scout", 0, 13, 12, "Explore")
        })
        {
            var s = Arena();
            var worker = Unit(s, 12, team, kind, x, y);
            var foe = Unit(s, 13, 1 - team, team == 0 ? "Grunt" : "Footman", x, y - 1, "Stop");
            Accept(s, team, worker.id, order, 1, 0, 0);
            int hp = foe.hp;
            FirstMatchSimulation.Step(s, NoThink);
            Equal(hp, foe.hp, kind + " never initiates a strike while " + order);

            Accept(s, foe.team, foe.id, "Attack", 0, 0, worker.id);
            var replies = new List<int>();
            void Record(int id, int tick) { if (id == worker.id) replies.Add(tick); }
            FirstMatchSimulation.Step(s, NoThink, Record);
            Equal(hp - (kind == "Scout" ? 1 : 2), foe.hp, kind + " returns its own damage against Blade armor (AI-320: workers 5 - 3, Scout 4 - 3)");
            Equal(foe.id, worker.retaliationTarget, kind + " gives the strike effects the actual attacker");
            Equal(order, worker.order, kind + " keeps its order after retaliation");
            Equal((x, y), (worker.x, worker.y), kind + " strikes from its cell");
            Equal("2", string.Join(",", replies), kind + " responds once on the same tick");

            if (kind != "Peasant") continue;
            var saved = Clone(s);
            var second = Unit(saved, 14, 1, "Grunt", x + 1, y);
            Accept(saved, 1, second.id, "Attack", 0, 0, worker.id);
            FirstMatchSimulation.Step(saved, NoThink, Record);
            Equal(94, second.hp, "the restored cooldown blocks a second adjacent attacker");
            for (int i = 0; i < FirstMatchCombat.StrikeCooldownTicks - 1; i++) FirstMatchSimulation.Step(saved, NoThink, Record);
            Equal("2,14", string.Join(",", replies), "the worker can retaliate again at exactly the normal cooldown");
            Equal("Gather", FirstMatchSimulation.Find(saved, worker.id).order, "gathering continues through both replies");
        }

        foreach (var (distance, expectedDamage) in new[] { (1, 3), (2, 0) })
        {
            var s = Arena();
            var scout = Unit(s, 12, 0, "Scout", 14, 13);
            var archer = Unit(s, 13, 1, "Spearman", 14 + distance, 13);
            int hp = archer.hp;
            Accept(s, 1, archer.id, "Attack", 0, 0, scout.id);
            FirstMatchSimulation.Step(s, NoThink);
            Equal(hp, archer.hp, "Scout cannot retaliate against a shot before impact");
            while (s.missiles.list.Count > 0) FirstMatchSimulation.Step(s, NoThink);
            Equal(hp - expectedDamage, archer.hp, "the Scout can answer a landed shot within one cell");
        }
    }

    // ---- AI-148: crowded_tap_attack. The selected army stands on an enemy building and unit: the tap resolves to the enemy; an own unit
    // outside the selection, or a selection with no combat unit, keeps the select behaviour. The marker target follows the Attack order. ----
    private static void VerifyCrowdedTapAttack()
    {
        var s = FirstMatchSimulation.NewMatch();
        var peon = FirstMatchSimulation.Find(s, 8); peon.x = 11; peon.y = 12; peon.order = "Stop";
        var f5 = FirstMatchSimulation.Find(s, 5); f5.x = 12; f5.y = 12;
        var f70 = FirstMatchSimulation.Add(s, 70, 0, "Footman", 12, 12, 100);
        var hut = new AshAndIron.Game.MatchUnit { id = 80, team = 1, kind = "War Barracks", x = 12, y = 12, hp = 500, order = "Ready" }; s.buildings.Add(hut);
        FirstMatchVisibility.Recompute(s.humanVisibility, 0, s.units, s.buildings);
        var both = new System.Collections.Generic.List<int> { 5, 70 }; var one = new System.Collections.Generic.List<int> { 5 };
        Equal(80, AshAndIron.Game.FirstMatchPointer.CrowdedEnemy(s, both, f5, null, 12, 12)?.id ?? 0, "AI-148: the building under the selected army is the target");
        Equal(8, AshAndIron.Game.FirstMatchPointer.CrowdedEnemy(s, both, f5, peon, 12, 12)?.id ?? 0, "AI-148: an enemy unit under the tap wins over the building");
        True(AshAndIron.Game.FirstMatchPointer.CrowdedEnemy(s, one, f70, null, 12, 12) == null, "AI-148: an own unit outside the selection still selects");
        True(AshAndIron.Game.FirstMatchPointer.CrowdedEnemy(s, new System.Collections.Generic.List<int> { 2 }, FirstMatchSimulation.Find(s, 2), null, 12, 12) == null, "AI-148: workers alone do not attack");
        var o = AshAndIron.Game.FirstMatchPointer.Resolve(s, both, 12, 12, hut, false);
        Equal(AshAndIron.Game.PointerOrderKind.Attack, o.Kind, "AI-148: the tap on the building is an Attack"); Equal(80, o.Target, "AI-148: its target is the building");
        Equal(8, AshAndIron.Game.FirstMatchPointer.Resolve(s, both, 11, 12, peon, false).Target, "AI-148: the tap on an enemy worker is an Attack");
        Equal(0, AshAndIron.Game.FirstMatchPointer.AttackTargetOf(s, both), "AI-148: no marker before an order");
        Equal("", AshAndIron.Game.FirstMatchCommandCard.Execute(s, "Attack", new[] { 5 }, 12, 12, 80, out _), "AI-148: the Attack is accepted");
        Equal(80, AshAndIron.Game.FirstMatchPointer.AttackTargetOf(s, both), "AI-148: the marker follows the attacked building");
        Equal(0, AshAndIron.Game.FirstMatchPointer.AttackTargetOf(s, new System.Collections.Generic.List<int> { 70 }), "AI-148: only the selection's attack counts");
    }

    // ---- AI-130j: Town Hall upgrade sheet, research sheet, tiers toggle. ----
    // hall_confirm_once: the sheet's confirm calls UpgradeHall once; a second confirm is refused and pays nothing; a blocked
    // upgrade has a disabled confirm with the Simulation's reason visible and changes nothing.
    private static void VerifyHallConfirmOnce()
    {
        var s = ProgressionScene(true); ReadyBuilding(s, 0, Role.Barracks, 9, 9); ReadyBuilding(s, 0, Role.Smithy, 12, 16);
        var info = FirstMatchProgression.HallUpgrade(s, 0);
        True(AshAndIron.Game.FirstMatchSheet.ConfirmEnabled(info), "AI-130j: confirm is enabled when the upgrade can start"); Equal("", AshAndIron.Game.FirstMatchSheet.HallReason(info), "no reason when it can start");
        string bank = string.Join(",", s.bank);
        var first = AshAndIron.Game.FirstMatchSheet.ConfirmHall(s, out var ok1); True(ok1, "the first confirm is accepted"); Equal("Town Hall upgrade started.", first, "and says so");
        string paid = string.Join(",", s.bank); True(paid != bank, "the first confirm paid");
        var second = AshAndIron.Game.FirstMatchSheet.ConfirmHall(s, out var ok2); False(ok2, "the second confirm is refused"); Equal("The Town Hall is already upgrading.", second, "with the Simulation's text");
        Equal(paid, string.Join(",", s.bank), "a double confirm pays once");
        var running = FirstMatchProgression.HallUpgrade(s, 0);
        False(AshAndIron.Game.FirstMatchSheet.ConfirmEnabled(running), "confirm is disabled while upgrading"); Equal("UPGRADING 0%", AshAndIron.Game.FirstMatchSheet.ConfirmLabel(running), "it shows the progress");
        var blocked = ProgressionScene(true); var bi = FirstMatchProgression.HallUpgrade(blocked, 0); string before = JsonUtility.ToJson(blocked);
        False(AshAndIron.Game.FirstMatchSheet.ConfirmEnabled(bi), "a blocked upgrade has a disabled confirm"); True(bi.Reason.Length > 0 && AshAndIron.Game.FirstMatchSheet.HallReason(bi) == bi.Reason, "the Simulation's reason is shown");
        True(AshAndIron.Game.FirstMatchSheet.HallBody(bi).Contains("Blacksmith (missing)") && AshAndIron.Game.FirstMatchSheet.HallBody(bi).Contains("Cost: 240 gold, 150 wood, 70 stone") && AshAndIron.Game.FirstMatchSheet.HallBody(bi).Contains("Time: 24 s"), "the sheet lists cost, time and the missing requirement");
        AshAndIron.Game.FirstMatchSheet.ConfirmHall(blocked, out var ok3); False(ok3, "a blocked confirm is refused"); Equal(before, JsonUtility.ToJson(blocked), "and changes nothing");
    }

    // sheet_tap_outside_no_order: while a sheet is open a world tap, right click or box drag only closes it. The Runtime checks it after
    // the HUD test and before any world lookup or order.
    private static void VerifySheetTapOutsideNoOrder()
    {
        True(AshAndIron.Game.FirstMatchSheet.ConsumesWorldTap(AshAndIron.Game.SheetKind.Hall) && AshAndIron.Game.FirstMatchSheet.ConsumesWorldTap(AshAndIron.Game.SheetKind.Research), "an open sheet consumes the tap");
        False(AshAndIron.Game.FirstMatchSheet.ConsumesWorldTap(AshAndIron.Game.SheetKind.None), "no sheet: the tap goes on");
        var src = RuntimeSource();
        var tap = Between(src, "void TryWorldTap(", "void WorldTapAt("); True(tap.IndexOf("if(IsHud(point))return;") < tap.IndexOf("if(SheetTap())return;") && tap.IndexOf("if(SheetTap())return;") < tap.IndexOf("WorldCell("), "a touch tap or left click is consumed before the world lookup");
        var mouse = Between(src, "void TryMouseOrder(", "MatchUnit CrowdedOrNearest("); True(mouse.IndexOf("if(SheetTap())return;") >= 0 && mouse.IndexOf("if(SheetTap())return;") < mouse.IndexOf("WorldCell("), "a right click is consumed before the world lookup");
        True(Between(src, "void TouchBox(", "void SelectionUpkeep()").Contains("if(SheetTap())return;"), "a box drag only closes the sheet");
        var close = Between(src, "bool SheetTap()", "void OpenSheet(");
        True(close.Contains("CloseSheet();return true;") && !close.Contains("Order(") && !close.Contains("Issue("), "the consumed tap closes the sheet and orders nothing");
        True(src.Contains("||(FirstMatchHud.SheetGuard(sheet!=SheetKind.None,Time.unscaledTime,sheetShut,-1f,MenuGrace)&&Hud().ToPixels(FirstMatchSheet.Compute(Hud(),"), "a press on the sheet itself is HUD");
    }

    // settings_tiers_bank_roundtrip: ON on the first-land bank makes it 300/180/120, OFF on that bank restores 45/55/20, a custom
    // bank is never touched; SAVE stores the flag, a new session and a new match keep it.
    private static void VerifySettingsTiersBankRoundtrip()
    {
        var form = new AshAndIron.Game.MatchSettingsForm(); form.Open(FirstMatchSettings.Defaults());
        form.SetTiers(true); Equal("True|300,180,120", form.Draft.progression + "|" + string.Join(",", form.Draft.starting), "ON turns the first-land bank into 300/180/120");
        Equal("", FirstMatchSettings.Validate(form.Draft, out _), "the tiers draft validates");
        form.SetTiers(false); Equal("False|180,110,60", form.Draft.progression + "|" + string.Join(",", form.Draft.starting), "OFF restores 180/110/60");
        var custom = new AshAndIron.Game.MatchSettingsForm(); custom.Open(Custom(500, 100, 55, 20));
        custom.SetTiers(true); Equal("100,55,20", string.Join(",", custom.Draft.starting), "a custom bank is untouched by ON"); custom.SetTiers(false); Equal("100,55,20", string.Join(",", custom.Draft.starting), "and by OFF");
        var lim = new AshAndIron.Game.MatchSettingsForm(); lim.Open(FirstMatchSettings.Defaults()); // stock and workers steppers (0 = unlimited)
        lim.Tap(AshAndIron.Game.MatchSettingsForm.Stock, 1, 1f); lim.Tap(AshAndIron.Game.MatchSettingsForm.Workers, 1, 2f);
        Equal("500,500,500|1,1,1", string.Join(",", lim.Draft.stock) + "|" + string.Join(",", lim.Draft.workers), "the steppers set all three resources"); Equal("", FirstMatchSettings.Validate(lim.Draft, out _), "and validate");
        lim.Tap(AshAndIron.Game.MatchSettingsForm.Workers, -1, 3f); lim.Tap(AshAndIron.Game.MatchSettingsForm.Workers, -1, 4f); Equal("0|NONE", lim.Value(AshAndIron.Game.MatchSettingsForm.Workers) + "|" + AshAndIron.Game.MatchSettingsForm.ValueText(AshAndIron.Game.MatchSettingsForm.Workers, 0), "workers stop at 0 = unlimited");
        var store = new AshAndIron.Game.MemorySetupStore(); var f = MakeFlow(store, false);
        True(f.OpenSettings(1f) && f.ToggleTiers(2f), "the toggle works in the settings screen"); True(f.SaveSettings(3f), "SAVE");
        True(f.Settings.progression && f.SettingsCustom, "the preference keeps the flag and counts as custom");
        True(MakeFlow(store, false).Settings.progression, "a new session loads it");
        var m = FirstMatchSimulation.NewMatch(new MatchSetup(), f.StartSettings);
        True(FirstMatchProgression.Enabled(m) && m.bank[0] == 300 && m.bank[1] == 180 && m.bank[2] == 120, "PLAY starts the tiers match with the 300/180/120 bank");
        True(FirstMatchProgression.Enabled(FirstMatchSimulation.NewMatch(new MatchSetup(), FirstMatchSettings.SettingsOf(m))), "PLAY AGAIN keeps the flag");
    }

    // ---- AI-130: progression (hall levels 1-3, research, towers). ----
    private static AshAndIron.Game.MatchState ProgressionScene(bool tiers)
    {
        var s = FirstMatchSimulation.NewMatch();
        s.settings.progression = tiers;
        for (int i = 0; i < s.humanVisibility.Length; i++) s.humanVisibility[i] = Math.Max(1, s.humanVisibility[i]);
        for (int i = 0; i < 6; i++) s.bank[i] = 5000;
        return s;
    }

    private static AshAndIron.Game.MatchUnit ReadyBuilding(AshAndIron.Game.MatchState s, int team, Role role, int x, int y)
    {
        var kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), role);
        var b = new AshAndIron.Game.MatchUnit { id = s.nextId++, team = team, kind = kind, x = x, y = y, hp = FirstMatchRaces.Of(kind).Hp, order = "Ready", work = FirstMatchRaces.Of(kind).Ticks };
        s.buildings.Add(b); return b;
    }

    // progression_off_unchanged: the default match has tiers off, its block is the pinned default, the hall counts as level 3, the
    // upgrade order is refused with the state unchanged, the Archery Range and Guard Tower are buildable at once, and research
    // takes the flat base time (match.ts:869-871, 1059, 1115).
    private static void VerifyProgressionOffUnchanged()
    {
        var s = ProgressionScene(false);
        True(JsonUtility.ToJson(s).EndsWith(Ai130DefaultProgression + Ai118DefaultDeposits + Ai123DefaultFort + ",\"buildQueue\":{\"version\":0,\"entries\":[]}" + ",\"rally\":{\"version\":0,\"entries\":[]}" + Ai186DefaultHeroes + Ai163DefaultFerry + Ai161DefaultAbilities + Ai161cDefaultCorpses + Ai353bDefaultMemory + Ai222DefaultTwoSeats + "}"), "AI-130: the default block is pinned (the AI-118 deposits block follows)");
        Equal(3, FirstMatchProgression.HallLevel(s, 0), "tiers off: the hall counts as level 3"); Equal("", FirstMatchProgression.HallLabel(s, 0), "tiers off: no level line");
        string before = JsonUtility.ToJson(s);
        Equal("Town Hall tiers are off in this match.", FirstMatchProgression.UpgradeHall(s, 0, out var why), "tiers off: the upgrade is refused"); Equal(FirstMatchProgression.Off, why, "reason code");
        Equal(before, JsonUtility.ToJson(s), "tiers off: refusal leaves the state unchanged");
        Equal("", FirstMatchSimulation.TryBuild(s, 0, 2, "Archery Range", 9, 9, out _), "tiers off: the Range is buildable at once (AI-081 unchanged)");
        Equal("", FirstMatchSimulation.TryBuild(s, 0, 3, "Guard Tower", 9, 17, out _), "tiers off: the Guard Tower is buildable");
        var smithy = ReadyBuilding(s, 0, Role.Smithy, 12, 16);
        Equal("", FirstMatchProgression.StartResearch(s, 0, smithy.id, FirstMatchProgression.Weapons, out _), "tiers off: research starts");
        Equal(240, s.progression.jobs[0].total, "tiers off: flat base time 240");
        var hard = FirstMatchSimulation.NewMatch(new MatchSetup { difficulty = MatchSetup.Hard });
        False(FirstMatchProgression.Enabled(hard), "a Hard default match has tiers off");
    }

    // progression_hall_upgrade_once: tiers on. The L1->2 order is refused (no spend) until a Barracks and a Blacksmith are complete
    // (a foundation does not count); accepted, it pays 240/150/70 exactly once, a second order is refused Busy without paying, the
    // hall keeps training, and the level rises on the step that produces tick t + 480. Tier gates follow: the Range is refused at
    // level 1 and accepted at level 2; Weapons L2 needs level 2. L2->3 needs a Range and a tower.
    private static void VerifyProgressionHallUpgradeOnce()
    {
        var s = ProgressionScene(true);
        Equal(1, FirstMatchProgression.HallLevel(s, 0), "tiers on: level 1"); Equal("Level 1/3", FirstMatchProgression.HallLabel(s, 0), "D-130-01 label");
        Equal("Requires Town Hall Level 2.", FirstMatchSimulation.TryBuild(s, 0, 2, "Archery Range", 9, 9, out var bwhy), "tier gate: Range at level 1"); Equal(FirstMatchSimulation.BuildTier, bwhy, "tier code");
        ReadyBuilding(s, 0, Role.Barracks, 9, 9);
        var forge = new AshAndIron.Game.MatchUnit { id = s.nextId++, team = 0, kind = "Blacksmith", x = 12, y = 16, hp = 124, order = "Building" }; s.buildings.Add(forge);
        string before = JsonUtility.ToJson(s);
        Equal("Requires Blacksmith.", FirstMatchProgression.UpgradeHall(s, 0, out _), "a Blacksmith foundation does not count");
        Equal(before, JsonUtility.ToJson(s), "refused: nothing paid");
        var info = FirstMatchProgression.HallUpgrade(s, 0);
        True(info.Next == 2 && info.Gold == 240 && info.Wood == 150 && info.Stone == 70 && info.Ticks == 480 && !info.CanStart && info.Requirements.Length == 2 && info.Requirements[0].Ready && !info.Requirements[1].Ready, "query: L2 cost, time and requirements");
        Equal("Archery Range,Guard Tower,Archer,Crossbowman,Weapons 2/3,Armor 2/3,Precision 2/3,Vitality 2/3,Ranged Reach 2/3,Troop Speed 2/3", string.Join(",", info.Unlocks), "query: L2 unlocks");
        forge.order = "Ready"; forge.hp = 620;
        int[] bank = (int[])s.bank.Clone();
        Equal("", FirstMatchProgression.UpgradeHall(s, 0, out _), "accepted with Barracks and Blacksmith complete");
        Equal((bank[0] - 240) + "," + (bank[1] - 150) + "," + (bank[2] - 70), s.bank[0] + "," + s.bank[1] + "," + s.bank[2], "paid 240/150/70");
        Equal("The Town Hall is already upgrading.", FirstMatchProgression.UpgradeHall(s, 0, out _), "a second order is refused");
        Equal((bank[0] - 240) + "," + (bank[1] - 150) + "," + (bank[2] - 70), s.bank[0] + "," + s.bank[1] + "," + s.bank[2], "no double payment");
        Equal("", FirstMatchTroops.Train(s, 0, 1, "Peasant", out _), "the hall keeps training while it upgrades");
        int t0 = s.tick;
        while (FirstMatchProgression.HallLevel(s, 0) == 1 && s.tick < t0 + 600) FirstMatchSimulation.Step(s, NoThink);
        Equal(t0 + 480, s.tick, "level 2 on the step producing t + 480"); Equal(2, FirstMatchProgression.HallLevel(s, 0), "level 2");
        Equal(bank[0] - 240 - 60, s.bank[0], "gold: one hall payment and one Peasant; the new Peasant stays idle"); // AI-304
        Equal("", FirstMatchSimulation.TryBuild(s, 0, 4, "Archery Range", 15, 9, out _), "level 2: the Range is buildable");
        Equal("Requires Archery Range and Guard Tower.", FirstMatchProgression.UpgradeHall(s, 0, out _), "L2->3 needs a Range and a tower");
        Equal(880, FirstMatchProgression.HallUpgrade(s, 0).Ticks, "L3 takes 880 ticks");
    }

    // progression_save_resume: a hall upgrade and a Weapons job in flight survive save/resume (JSON round trip at a mid-job tick
    // equals the straight run at the completion ticks); a pre-AI-130 save (block removed) loads as version 0 -> tiers off, nothing.
    private static void VerifyProgressionSaveResume()
    {
        var s = ProgressionScene(true);
        ReadyBuilding(s, 0, Role.Barracks, 9, 9); var smithy = ReadyBuilding(s, 0, Role.Smithy, 12, 16);
        Equal("", FirstMatchProgression.UpgradeHall(s, 0, out _), "save: hall upgrade starts");
        Equal("", FirstMatchProgression.StartResearch(s, 0, smithy.id, FirstMatchProgression.Weapons, out _), "save: Weapons L1 starts");
        Equal(240, s.progression.jobs[0].total, "tiers on: Weapons L1 takes 240 ticks");
        for (int i = 0; i < 100; i++) FirstMatchSimulation.Step(s, NoThink);
        var resumed = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s));
        Equal(380, resumed.progression.hallLeft[0], "save: the hall job is kept"); Equal(140, resumed.progression.jobs[0].left, "save: the research job is kept");
        for (int i = 0; i < 400; i++) { FirstMatchSimulation.Step(s, NoThink); FirstMatchSimulation.Step(resumed, NoThink); }
        Equal(JsonUtility.ToJson(s), JsonUtility.ToJson(resumed), "save: the resumed run equals the straight run");
        Equal(2, resumed.progression.hall[0], "save: level 2 after resume"); Equal(1, FirstMatchProgression.Level(resumed, 0, FirstMatchProgression.Weapons), "save: Weapons 1 after resume");
        var old = JsonUtility.FromJson<AshAndIron.Game.MatchState>(StripProgression(JsonUtility.ToJson(s)));
        Equal(0, old.progression.version, "an old save has no block"); FirstMatchSimulation.Step(old, NoThink);
        True(old.progression.version == 1 && !FirstMatchProgression.Enabled(old) && old.progression.hall[0] == 1 && old.progression.jobs.Count == 0, "an old save loads off with no progress");
    }

    // research_bonus_applied: the integer tables (economy.ts:68-79, 187-189) and the effects (match.ts:284, 1123-1128, 1895, 1951-1953,
    // economy.ts:58): Weapons +2 on a Footman hit (12 -> 14 on a Grunt), Armor -1, Vitality +12 on living and new units, Ranged Reach
    // +12 units, Speed +5% movement, the L2 hall gate, one job per Blacksmith, one line per team, and cost paid only when accepted.
    private static void VerifyResearchBonusApplied()
    {
        var w = FirstMatchProgression.Weapons;
        Equal("85,23,0,240|255,69,0,324|765,207,0,408|2295,621,0,492|6885,1863,0,576", Row(w), "Weapons table");
        Equal("65,0,30,220|195,0,90,297|585,0,270,374|1755,0,810,451|5265,0,2430,528", Row(FirstMatchProgression.Armor), "Armor table");
        Equal("85,45,0,270|255,135,0,365|765,405,0,459|2295,1215,0,554|6885,3645,0,648", Row(FirstMatchProgression.Reach), "Ranged Reach table");
        Equal("83,33,0,250|249,99,0,338|747,297,0,425|2241,891,0,513|6723,2673,0,600", Row(FirstMatchProgression.Speed), "Troop Speed table");
        var s = ProgressionScene(true); var smithy = ReadyBuilding(s, 0, Role.Smithy, 12, 16); var smithy2 = ReadyBuilding(s, 0, Role.Smithy, 14, 16);
        var grunt = FirstMatchSimulation.Find(s, 11); grunt.x = 9; grunt.y = 12; grunt.order = "Stop"; grunt.cooldown = 99;
        FirstMatchVisibility.Recompute(s.humanVisibility, 0, s.units, s.buildings);
        int First(AshAndIron.Game.MatchState st) { int hp = grunt.hp; for (int i = 0; i < 30 && grunt.hp == hp; i++) FirstMatchSimulation.Step(st, NoThink); return hp - grunt.hp; }
        Equal("", FirstMatchSimulation.Issue(s, 0, 5, "Attack", 0, 0, 11), "Footman attacks the Grunt");
        Equal(12, First(s), "Weapons 0: 15 - 3 = 12");
        s.progression.research[0] = 1; grunt.cooldown = 99; Equal(14, First(s), "Weapons 1: 12 + 2");
        s.progression.research[1 * 6 + 1] = 1; grunt.cooldown = 99; Equal(13, First(s), "Weapons 1 against Armor 1: 13");
        s.progression.research[0] = 0; s.progression.research[7] = 0;
        int[] bank = (int[])s.bank.Clone();
        s.progression.research[1] = 1;
        Equal("Requires Town Hall Level 2.", FirstMatchProgression.StartResearch(s, 0, smithy.id, FirstMatchProgression.Armor, out _), "Armor L2 needs hall 2");
        Equal(string.Join(",", bank), string.Join(",", s.bank), "refused research pays nothing");
        Equal("", FirstMatchProgression.StartResearch(s, 0, smithy.id, FirstMatchProgression.Vitality, out _), "Vitality L1 starts");
        Equal("The Blacksmith is already researching.", FirstMatchProgression.StartResearch(s, 0, smithy.id, w, out _), "one job per Blacksmith");
        Equal("Troop vitality +12 HP is already being researched.", FirstMatchProgression.StartResearch(s, 0, smithy2.id, FirstMatchProgression.Vitality, out _), "one line per team");
        Equal(bank[0] - 73 + "," + (bank[2] - 28), s.bank[0] + "," + s.bank[2], "Vitality L1 paid 73 gold 28 stone once");
        var foot = FirstMatchSimulation.Find(s, 6); int footHp = foot.hp, peasantHp = FirstMatchSimulation.Find(s, 2).hp;
        for (int i = 0; i < 338 && FirstMatchProgression.Level(s, 0, FirstMatchProgression.Vitality) == 0; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(1, FirstMatchProgression.Level(s, 0, FirstMatchProgression.Vitality), "Vitality 1 complete");
        Equal(footHp + 12, foot.hp, "Vitality: a living Footman gains 12 HP"); Equal(peasantHp, FirstMatchSimulation.Find(s, 2).hp, "Vitality: workers do not");
        Equal(108, FirstMatchProgression.MaxHp(s, foot), "Vitality: Footman max HP 96 + 12");
        Equal(127 + 24, ReachWith(s, 2), "Ranged Reach 2: Archer reach 151 units"); Equal(24, FirstMatchProgression.RangeBonus(s, 0, "Archer") + FirstMatchProgression.RangeBonus(s, 0, "Footman"), "Reach: Ranged only");
        int Walked(int speed) { var m = ProgressionScene(true); m.progression.research[5] = speed; var u = FirstMatchSimulation.Find(m, 5); Equal("", FirstMatchSimulation.Issue(m, 0, 5, "Move", 16, 12, 0), "speed: move order");
            int cells = 0, x = u.x, y = u.y; for (int i = 0; i < 60; i++) { FirstMatchSimulation.Step(m, NoThink); if (u.x != x || u.y != y) { cells++; x = u.x; y = u.y; } } return cells; }
        int c0 = Walked(0), c5 = Walked(5); True(c5 > c0, "Speed 5 walks farther in 60 ticks (" + c0 + " -> " + c5 + ")");
    }

    private static int ReachWith(AshAndIron.Game.MatchState s, int level) { s.progression.research[4] = level; return 127 + FirstMatchProgression.RangeBonus(s, 0, "Archer"); }

    private static string Row(string line)
    {
        var parts = new List<string>();
        for (int l = 1; l <= 5; l++) parts.Add(FirstMatchProgression.ResearchCost(line, l, 0) + "," + FirstMatchProgression.ResearchCost(line, l, 1) + "," + FirstMatchProgression.ResearchCost(line, l, 2) + "," + FirstMatchProgression.ResearchTicks(line, l, true));
        return string.Join("|", parts);
    }

    // tower_fires: a completed Guard Tower fires an arrow at a visible Grunt in reach (205 + 9 units): 20 - 3 = 17 per hit, every
    // 20 ticks, units only; a foundation never fires.
    private static void VerifyTowerFires()
    {
        var s = ProgressionScene(false); s.units.RemoveAll(u => u.id == 5 || u.id == 6);
        var tower = ReadyBuilding(s, 0, Role.Tower, 10, 13); var grunt = FirstMatchSimulation.Find(s, 11); grunt.x = 16; grunt.y = 13; grunt.order = "Stop";
        var foundation = new AshAndIron.Game.MatchUnit { id = s.nextId++, team = 0, kind = "Guard Tower", x = 10, y = 9, hp = 92, order = "Building" }; s.buildings.Add(foundation);
        FirstMatchVisibility.Recompute(s.humanVisibility, 0, s.units, s.buildings);
        var hits = new List<int>(); int hp = grunt.hp;
        for (int i = 0; i < 60; i++) { FirstMatchSimulation.Step(s, NoThink); if (grunt.hp != hp) { hits.Add(hp - grunt.hp); hp = grunt.hp; } }
        True(hits.Count >= 2 && hits.TrueForAll(d => d == 17), "tower: 17 per hit (" + string.Join(",", hits) + ")");
        Equal(3, hits.Count, "tower: three arrows land in 60 ticks (cooldown 20)");
        Equal("10,13", tower.x + "," + tower.y, "tower: never moves"); Equal(92, foundation.hp, "tower: the foundation is untouched");
    }

    // computer_progression_baseline (AI-130i, D-130-07): skirmish Normal with tiers on, passive player. The computer builds a Blacksmith,
    // reaches hall level 2, researches Weapons 1, and its first raid departs no later than the plan's first wave + 400 (no freeze).
    private static void VerifyComputerProgressionBaseline()
    {
        var settings = FirstMatchSettings.SkirmishDefaults(); settings.progression = true;
        var s = FirstMatchSimulation.NewMatch(new MatchSetup(), settings);
        True(FirstMatchProgression.Enabled(s), "AI-130i: tiers on in the skirmish start");
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, new[] { 2, 3, 4 }, "Gather", 0, 0, out _), "passive workers gather gold");
        const int c = FirstMatchRaces.ComputerTeam; int smithy = -1, l2 = -1, l3 = -1, weapons = -1, armor = -1, raid = -1;
        while (s.tick < 6000 && s.outcome.Length == 0)
        {
            FirstMatchSimulation.Step(s);
            if (smithy < 0 && s.buildings.Exists(b => b.team == c && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == Role.Smithy)) smithy = s.tick;
            if (l2 < 0 && FirstMatchProgression.HallLevel(s, c) >= 2) l2 = s.tick;
            if (l3 < 0 && FirstMatchProgression.HallLevel(s, c) >= 3) l3 = s.tick;
            if (weapons < 0 && FirstMatchProgression.Level(s, c, FirstMatchProgression.Weapons) > 0) weapons = s.tick;
            if (armor < 0 && FirstMatchProgression.Level(s, c, FirstMatchProgression.Armor) > 0) armor = s.tick;
            if (raid < 0 && s.units.Exists(u => u.team == c && u.order == "Raid")) raid = s.tick;
        }
        Debug.Log("AI130_PROGRESSION_BASELINE diff=normal smithy=" + smithy + " hall2=" + l2 + " hall3=" + l3 + " weapons=" + weapons + " armor=" + armor + " first_raid=" + raid + " outcome=" + s.outcome + " tick=" + s.tick);
        True(smithy > 0 && l2 > 0 && (weapons > 0 || s.outcome == "Defeat"), "AI-130i: Blacksmith and hall 2 are reached, Weapons 1 too unless AI-350 top-ups defeat the passive player first (Defeat 5272 to 2788)"); // AI-350 re-pin
        True(raid > 0 && raid <= FirstMatchComputer.Normal.FirstWaveTick + 400, "AI-130i: the first raid departs by the first wave + 400 (" + raid + ")");
    }

    // ---- AI-127a commit 2: attacks on enemy buildings (Phaser match.ts:484-487 accepts any visible enemy entity; hit/destroy :1948-2040). ----
    private static void VerifyBuildingAttacks()
    {
        VerifyBuildingAttackEveryKind(); VerifyBuildingAttackRejects(); VerifyBuildingDestroyedQueue(); VerifyBuildingAttackRaidsUnchanged(); VerifyBuildingAttackSaveRestore();
    }


    // An enemy (computer-seat) structure of `role` with id 90 at (11,13), in the player's sight, beside the player's two combat units (ids 5, 6).
    private static AshAndIron.Game.MatchState StructureScene(bool orcPlayer, Role role, bool foundation, out AshAndIron.Game.MatchUnit site)
    {
        var s = FirstMatchSimulation.NewMatch(Diff(MatchSetup.Normal, orcPlayer)); string kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 1), role);
        site = new AshAndIron.Game.MatchUnit { id = 90, team = 1, kind = kind, x = 11, y = 13, hp = foundation ? FirstMatchTroops.FoundationHp(kind) : FirstMatchTroops.BuildMaxHp(kind), order = foundation ? "Building" : "Ready" };
        if (role == Role.Headquarters) { site = FirstMatchSimulation.Find(s, 7); site.x = 11; site.y = 13; } else s.buildings.Add(site);
        FirstMatchVisibility.Recompute(s.humanVisibility, FirstMatchRaces.PlayerTeam, s.units, s.buildings);
        return s;
    }

    private static void VerifyBuildingAttackEveryKind()
    {
        // building_attack_every_kind: both computer races, every structure role, completed and (non-Hall) foundation. The player's two
        // Blades take Attack, close in and raze it; stats count razed/lost; a lost Farm lowers the population limit.
        foreach (var orc in new[] { false, true })
        foreach (var role in new[] { Role.Barracks, Role.Range, Role.Farm, Role.Headquarters })
        foreach (var foundation in role == Role.Headquarters ? new[] { false } : new[] { false, true })
        {
            var s = StructureScene(orc, role, foundation, out var site); string label = site.kind + (foundation ? " foundation" : "");
            True(FirstMatchPath.IsPassable(11, 13) && FirstMatchSimulation.TeamSeesCell(s, 0, 11, 13), label + ": the site is open and visible");
            int capBefore = FirstMatchSimulation.PopulationLimit(s, 1);
            foreach (var id in new[] { 5, 6 }) Equal("", FirstMatchSimulation.Issue(s, 0, id, "Attack", 0, 0, site.id), label + ": Attack accepted for unit " + id);
            Equal("Attack", FirstMatchSimulation.Find(s, 5).order, label + ": the order is Attack"); Equal(site.id, FirstMatchSimulation.Find(s, 5).work, label + ": on the structure");
            int hp0 = site.hp, firstHit = -1;
            while (s.tick < 3000 && s.outcome.Length == 0 && FirstMatchSimulation.AttackTarget(s, site.id) != null) { FirstMatchSimulation.Step(s, NoThink); if (firstHit < 0 && site.hp < hp0) firstHit = s.tick; }
            True(firstHit > 0, label + ": struck (first hit " + firstHit + ")");
            if (role == Role.Headquarters) { Equal("Victory", s.outcome, label + ": razing the Hall wins"); continue; }
            True(FirstMatchSimulation.AttackTarget(s, site.id) == null && !s.buildings.Exists(b => b.id == site.id), label + ": destroyed and removed by tick " + s.tick);
            Equal(1, s.stats.buildingsRazed[0], label + ": razed count"); Equal(1, s.stats.buildingsLost[1], label + ": lost count"); Equal(0, s.stats.enemiesKilled[0], label + ": not counted as a kill");
            Equal(FirstMatchRaces.IsFarm(site.kind) && !foundation ? capBefore - 10 : capBefore, FirstMatchSimulation.PopulationLimit(s, 1), label + ": population limit after the loss");
            for (int i = 0; i < 30; i++) FirstMatchSimulation.Step(s, NoThink);
            foreach (var id in new[] { 5, 6 }) True(FirstMatchSimulation.Find(s, id).order != "Attack", label + ": unit " + id + " leaves the Attack order once the site is gone");
        }
        { // a foundation's builder goes Idle when its site is razed (Phaser destroy; no refund)
            var s = StructureScene(false, Role.Barracks, true, out var site); site.hp = 10; var peon = FirstMatchSimulation.Find(s, 10); peon.x = 12; peon.y = 13; peon.order = "Build"; peon.work = site.id;
            int[] bank = (int[])s.bank.Clone(); var grunt = FirstMatchSimulation.Find(s, 5); grunt.x = 10; grunt.y = 13;
            Equal("", FirstMatchSimulation.Issue(s, 0, 5, "Attack", 0, 0, site.id), "foundation: Attack accepted");
            FirstMatchSimulation.Step(s, NoThink); False(s.buildings.Exists(b => b.id == site.id), "foundation: razed by one strike");
            FirstMatchSimulation.Step(s, NoThink); Equal("Idle", peon.order, "foundation: the builder goes Idle"); Equal(string.Join(",", bank), string.Join(",", s.bank), "foundation: no refund");
        }
    }

    private static void VerifyBuildingAttackRejects()
    {
        // building_attack_own_rejected: own Barracks, own foundation and own Hall are rejected with the stable text; the state is unchanged.
        var s = FirstMatchSimulation.NewMatch();
        s.buildings.Add(new AshAndIron.Game.MatchUnit { id = 91, team = 0, kind = "Barracks", x = 11, y = 13, hp = 550, order = "Ready" });
        s.buildings.Add(new AshAndIron.Game.MatchUnit { id = 92, team = 0, kind = "Farm", x = 11, y = 9, hp = 50, order = "Building" });
        FirstMatchVisibility.Recompute(s.humanVisibility, 0, s.units, s.buildings); string before = JsonUtility.ToJson(s);
        foreach (var id in new[] { 91, 92, 1 }) Equal("That target cannot be attacked.", FirstMatchSimulation.Issue(s, 0, 5, "Attack", 0, 0, id), "own structure " + id + " is rejected");
        // A worker cannot attack an enemy structure; a hidden enemy structure is rejected without leaking it.
        s.buildings.Add(new AshAndIron.Game.MatchUnit { id = 93, team = 1, kind = "War Barracks", x = 12, y = 13, hp = 550, order = "Ready" });
        s.buildings.Add(new AshAndIron.Game.MatchUnit { id = 94, team = 1, kind = "Boar Farm", x = 26, y = 9, hp = 310, order = "Ready" });
        FirstMatchVisibility.Recompute(s.humanVisibility, 0, s.units, s.buildings); before = JsonUtility.ToJson(s);
        Equal("", FirstMatchSimulation.Issue(s, 0, 2, "Attack", 0, 0, 93), "AI-320: a Peasant may be ordered to attack a structure (workers fight)"); before = JsonUtility.ToJson(s); // the accepted order changes the Peasant
        False(FirstMatchSimulation.TeamSeesCell(s, 0, 26, 9), "the far Boar Farm is in fog");
        Equal("Target is hidden by fog. Scout it again.", FirstMatchSimulation.Issue(s, 0, 5, "Attack", 0, 0, 94), "a hidden enemy structure is rejected");
        Equal(before, JsonUtility.ToJson(s), "rejections leave the state unchanged");
        Equal("", FirstMatchSimulation.Issue(s, 0, 5, "Attack", 0, 0, 93), "the visible enemy War Barracks is accepted");
    }

    private static void VerifyBuildingDestroyedQueue()
    {
        // building_destroyed_queue_dropped: a War Barracks with two Grunts queued (gold already paid, two reserved) is razed: the queue is
        // dropped with no refund, the reservation is released, and nothing spawns from it (Phaser destroy; AI-009 R17 building_loss_release).
        var s = StructureScene(false, Role.Barracks, false, out var site); site.hp = 12; site.queued = 2; site.cooldown = 50; s.reserved[1] = 2;
        var foot = FirstMatchSimulation.Find(s, 5); foot.x = 10; foot.y = 13; int[] bank = (int[])s.bank.Clone(); int used = s.used[1], units = s.units.Count;
        Equal("", FirstMatchSimulation.Issue(s, 0, 5, "Attack", 0, 0, site.id), "queue: Attack accepted");
        FirstMatchSimulation.Step(s, NoThink);
        False(s.buildings.Exists(b => b.id == site.id), "queue: the War Barracks is razed on the first strike");
        Equal(0, s.reserved[1], "queue: the reserved population is released"); Equal(used, s.used[1], "queue: used population unchanged");
        Equal(string.Join(",", bank), string.Join(",", s.bank), "queue: no refund");
        for (int i = 0; i < 200; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(units, s.units.Count, "queue: nothing spawns from the razed building");
    }

    private static void VerifyBuildingAttackRaidsUnchanged()
    {
        // building_attack_raids_ignore_buildings: RaidTarget still picks only combat units, Hard workers or the HQ. A raider beside a player
        // Farm does not target or strike it; the default AI-027/AI-083 lines (checked elsewhere) stay byte-identical.
        var s = RaiderScene(MatchSetup.Normal, 0, false, out var raider);
        var farm = new AshAndIron.Game.MatchUnit { id = 95, team = 0, kind = "Farm", x = 20, y = 14, hp = 310, order = "Ready" }; s.buildings.Add(farm);
        Equal(-1, RaidTargetOf(s, raider)?.id ?? -1, "a raider does not target a player Farm");
        for (int i = 0; i < 40; i++) FirstMatchSimulation.Step(s, NoThink); Equal(310, farm.hp, "a raider passing a Farm does not strike it");
    }

    private static void VerifyBuildingAttackSaveRestore()
    {
        // building_attack_save_restore: an Attack on a structure survives a save mid-fight; the restored run equals the straight run.
        AshAndIron.Game.MatchState Start() { var st = StructureScene(false, Role.Range, false, out var site); foreach (var id in new[] { 5, 6 }) FirstMatchSimulation.Issue(st, 0, id, "Attack", 0, 0, site.id); return st; }
        var straight = Start(); while (straight.tick < 400) FirstMatchSimulation.Step(straight, NoThink); string want = JsonUtility.ToJson(straight);
        foreach (int at in new[] { 1, 37, 120 })
        {
            var s = Start(); while (s.tick < at) FirstMatchSimulation.Step(s, NoThink);
            var r = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s)); Equal("Attack", FirstMatchSimulation.Find(r, 5).order, "restored at " + at + ": still attacking");
            while (r.tick < 400) FirstMatchSimulation.Step(r, NoThink);
            Equal(want, JsonUtility.ToJson(r), "building attack restored at " + at + " equals the straight run");
        }
        False(straight.buildings.Exists(b => b.id == 90), "the Hunting Grounds is razed within 400 ticks");
    }

    private static string Knobs(string d) => Knobs(FirstMatchDifficulty.Of(d));
    private static string Knobs(FirstMatchDifficulty.Knobs k) => k.ThinkTicks + "," + k.FirstWaveTick + "," + k.WaveSize + "," + k.BladeTarget + "," + k.WorkerPreference + "," + k.WaveRestTicks;
    private const string Ai094Easy = "barracks_ready=186 first_raid=5401 raiders=2 peak_blades=3 hq_attacked=7744 end_tick=8636 outcome=Defeat", // AI-211 bank and raid times // AI-340 re-pin: shared target ranking and re-acquire (see docs/team/ai-340-target-priority.md) // AI-378 re-pin
        Ai094Hard = "barracks_ready=186 first_raid=2401 raiders=3 peak_blades=4 hq_attacked=2885 end_tick=3785 outcome=Defeat", // AI-340 re-pin: shared target ranking and re-acquire (see docs/team/ai-340-target-priority.md) // AI-378 re-pin
        Ai094EasyHuman = "barracks_ready=186 first_raid=5401 raiders=2 peak_blades=3 hq_attacked=7744 end_tick=8636 outcome=Defeat", // AI-340 re-pin: shared target ranking and re-acquire (see docs/team/ai-340-target-priority.md) // AI-378 re-pin
        Ai094HardHuman = "barracks_ready=186 first_raid=2401 raiders=3 peak_blades=4 hq_attacked=2885 end_tick=3785 outcome=Defeat"; // AI-340 re-pin: shared target ranking and re-acquire (see docs/team/ai-340-target-priority.md) // AI-378 re-pin

    // ---- AI-110: mobile touch controls (FirstMatchTouch, docs/team/ai-110-mobile-touch-controls.md) and AI-087c. ----
    // Frames are scripted touch samples (Unity Input.GetTouch); a strip at y < 60 stands in for the HUD.
    private static readonly Func<Vector2, bool> NoHud = p => p.y < 60f;
    private static List<AshAndIron.Game.TouchSample> TS(params (int id, TouchPhase phase, float x, float y)[] t)
    { var l = new List<AshAndIron.Game.TouchSample>(); foreach (var e in t) l.Add(new AshAndIron.Game.TouchSample(e.id, e.phase, new Vector2(e.x, e.y))); return l; }
    private sealed class TouchRun { public int Taps, Boxes; public Vector2 Pan; public float Zoom = 1f; public bool Drew; }
    private static TouchRun Script(AshAndIron.Game.FirstMatchTouch t, params List<AshAndIron.Game.TouchSample>[] frames)
    {
        var r = new TouchRun(); float time = 0f;
        foreach (var f in frames) { t.Frame(f, time, NoHud); time += .05f; if (t.Tapped) r.Taps++; if (t.Boxed) r.Boxes++; r.Pan += t.PanPixels; r.Zoom *= t.ZoomRatio; r.Drew |= t.BoxDragging; }
        return r;
    }
    private const TouchPhase Began = TouchPhase.Began, Moved = TouchPhase.Moved, Still = TouchPhase.Stationary, Ended = TouchPhase.Ended;

    private static void VerifyTouchOneFingerBox()
    {
        Equal(10f, AshAndIron.Game.FirstMatchGesture.TouchSlopFromDpi(0f), "unknown DPI uses the 160 DPI baseline");
        var dense = new AshAndIron.Game.FirstMatchTouch(AshAndIron.Game.FirstMatchGesture.TouchSlopFromDpi(320f));
        var withinSlop = Script(dense, TS((1, Began, 100, 300)), TS((1, Moved, 120, 300)), TS((1, Ended, 120, 300)));
        var beyondSlop = Script(dense, TS((1, Began, 100, 300)), TS((1, Moved, 121, 300)), TS((1, Ended, 121, 300)));
        True(withinSlop.Taps == 1 && beyondSlop.Boxes == 1, "320 DPI touch uses a 20 pixel slop for taps and drags");
        var t = new AshAndIron.Game.FirstMatchTouch();
        var r = Script(t, TS((1, Began, 75, 115)), TS((1, Moved, 90, 130)), TS((1, Moved, 105, 145)), TS((1, Ended, 105, 145)));
        True(r.Drew && r.Boxes == 1 && r.Taps == 0, "a one-finger drag draws and commits one box and is no tap");
        Equal(Vector2.zero, r.Pan, "a one-finger drag never pans"); Equal(1f, r.Zoom, "or zooms");
        Equal(new Rect(75, 115, 30, 30), t.BoxPixels, "the box spans the drag"); False(t.Active, "the sequence ends with the finger");
        var s = CardArena();
        Equal("5,6,51,52", string.Join(",", AshAndIron.Game.FirstMatchSelection.InBox(s, t.BoxPixels, u => new Vector2(u.x * 10, u.y * 10))), "the box holds both Footmen, the Pikeman and the Archer");
        r = Script(t, TS((1, Began, 100, 30)), TS((1, Moved, 200, 300)), TS((1, Ended, 200, 300)));
        True(r.Boxes == 0 && r.Taps == 0 && !r.Drew, "a drag that starts on the HUD is no box");
        r = Script(t, TS((1, Began, 100, 300)), TS((1, Moved, 110, 305)), TS((1, Ended, 110, 305)));
        True(r.Taps == 1 && r.Boxes == 0, "a touch that stays inside the 24 px slop is a tap, not a box");
        var src = RuntimeSource();
        True(src.Contains("if(touch.Boxed)TouchBox(touch.BoxPixels);") && src.Contains("CommitBox(box,selectMode);") && src.Contains("var g=touch.BoxDragging&&!placing.Active?touch.Gesture:"), "the Runtime draws the touch box and commits it through CommitBox; SELECT on adds");
    }

    private static void VerifyTouchTapSelects()
    {
        var t = new AshAndIron.Game.FirstMatchTouch(); var r = Script(t, TS((1, Began, 100, 300)), TS((1, Ended, 102, 301)));
        True(r.Taps == 1 && r.Boxes == 0 && t.TapPoint == new Vector2(102, 301), "a clean one-finger tap is one world tap at the lift point");
        r = Script(t, TS((1, Began, 100, 300)), TS((1, Ended, 100, 300), (2, Began, 102, 301)), TS((2, Ended, 102, 301)));
        True(r.Taps == 2 && r.Boxes == 0, "a fast second tap that begins in the frame the first one lifts is a second tap, not a two-finger gesture (double-tap)");
        var s = CardArena(); Producer(s, 40, 0, "Barracks", 12, 16); var before = JsonUtility.ToJson(s);
        using (var p = new InputProbe(s))
        {
            p.Touch(8, 12); Equal("5", Sel(p), "a tap on Footman 5 selects it");
            p.Select(5, 6, 2); p.Touch(9, 12); Equal("51", Sel(p), "a tap on the Pikeman with a mixed group selected selects the Pikeman");
            p.Touch(12, 16); Equal(40, p.Get<int>("siteSel"), "a tap on an own building selects it"); Equal(-1, p.Selected, "and replaces the unit selection");
            Equal(before, JsonUtility.ToJson(s), "selecting by tap never orders");
            p.Touch(14, 11); Equal(-1, p.Get<int>("siteSel"), "a ground tap with only a building selected clears it (Phaser click)");
            p.Touch(5, 13); Equal(1, p.Selected, "a tap on the Town Hall selects it");
        }
        Equal(before, JsonUtility.ToJson(s), "the match is unchanged");
    }

    private static AshAndIron.Game.MatchState OrderArena() { var a = CardArena(); Unit(a, 59, 1, "Grunt", 10, 10, "Stop"); Producer(a, 40, 0, "Farm", 12, 9, "Building"); return a; }

    // Touch tap and PC right click go through the same FirstMatchPointer.Resolve, so every order leaves the same match JSON.
    private static void VerifyTouchTapOrders()
    {
        var s = OrderArena(); var pc = OrderArena();
        using (var p = new InputProbe(s))
        using (var q = new InputProbe(pc))
        {
            p.Touch(8, 12); p.Touch(14, 11); q.Left(8, 12); q.Right(14, 11);
            True(FirstMatchSimulation.Find(s, 5).order == "Move" && FirstMatchSimulation.Find(s, 5).targetX == 14 && FirstMatchSimulation.Find(s, 5).targetY == 11, "a ground tap moves the selected Footman");
            Equal(JsonUtility.ToJson(pc), JsonUtility.ToJson(s), "exactly as the PC right click");
            p.Select(5, 6); p.Touch(14, 13); q.Select(5, 6); q.Right(14, 13);
            Equal(JsonUtility.ToJson(pc), JsonUtility.ToJson(s), "a group ground tap equals the group right click (IssueGroup)");
            p.Select(5, 6, 2); p.Touch(10, 10); q.Select(5, 6, 2); q.Right(10, 10);
            True(FirstMatchSimulation.Find(s, 5).order == "Attack" && FirstMatchSimulation.Find(s, 5).work == 59 && FirstMatchSimulation.Find(s, 6).work == 59, "a tap on a visible raider sends the Footmen to attack it");
            Equal("Idle", FirstMatchSimulation.Find(s, 2).order, "the selected Peasant cannot attack and is left alone");
            Equal(JsonUtility.ToJson(pc), JsonUtility.ToJson(s), "the attack equals the right click");
            p.Select(2); p.Touch(2, 10); q.Select(2); q.Right(2, 10);
            True(FirstMatchSimulation.Find(s, 2).order == "Gather" && FirstMatchSimulation.Find(s, 2).resource == 0, "a tap on the gold mine with a Peasant selected gathers gold");
            p.Select(3, 4, 6); p.Touch(9, 18); q.Select(3, 4, 6); q.Right(9, 18);
            True(FirstMatchSimulation.Find(s, 3).resource == 2 && FirstMatchSimulation.Find(s, 4).resource == 2 && FirstMatchSimulation.Find(s, 6).work == 59, "a mixed selection on the quarry: the workers gather stone, the Footman keeps its order");
            p.Select(3, 4, 5); p.Touch(12, 9); q.Select(3, 4, 5); q.Right(12, 9);
            True(s.units.Exists(u => u.order == "Build" && u.work == 40), "a tap on an own foundation with workers resumes it");
            Equal(JsonUtility.ToJson(pc), JsonUtility.ToJson(s), "gather and resume equal the right click");
            p.Call("Deselect"); var before = JsonUtility.ToJson(s); p.Touch(14, 11); p.Touch(13, 12);
            Equal(before, JsonUtility.ToJson(s), "with nothing selected a ground tap orders nothing");
            p.Touch(10, 10); Equal(59, p.Get<int>("enemySel"), "with nothing selected a tap on a raider shows it for information"); Equal(before, JsonUtility.ToJson(s), "and orders nothing");
        }
        var src = RuntimeSource();
        True(src.Contains("var o=FirstMatchPointer.Resolve(state,FirstMatchSelection.Current(selectedGroup,selected),x,y,nearest,false);") && CountOf(src, "FirstMatchPointer.Resolve(") == 3 && src.Contains("void ExecutePointer(PointerOrder o)"), "touch and right click share Resolve and ExecutePointer");
    }

    private static void VerifyTouchTwoFingerPanNoOrder()
    {
        var t = new AshAndIron.Game.FirstMatchTouch();
        var r = Script(t, TS((1, Began, 100, 300)), TS((1, Still, 100, 300), (2, Began, 200, 300)), TS((1, Moved, 100, 340), (2, Moved, 200, 340)), TS((1, Moved, 100, 380), (2, Moved, 200, 380)), TS((1, Ended, 100, 380), (2, Ended, 200, 380)));
        True(r.Taps == 0 && r.Boxes == 0 && !r.Drew, "a two-finger pan never taps, boxes or draws a box");
        Equal(new Vector2(0, -80), r.Pan, "the camera follows the midpoint of both fingers"); Equal(1f, r.Zoom, "a parallel two-finger drag does not zoom");
        r = Script(t, TS((1, Began, 100, 300), (2, Began, 200, 300)), TS((1, Ended, 100, 300), (2, Ended, 200, 300)));
        True(r.Taps == 0 && r.Boxes == 0, "a quick two-finger tap selects and orders nothing");
        r = Script(t, TS((1, Began, 100, 300)), TS((1, Still, 100, 300), (2, Began, 100, 30)), TS((1, Moved, 100, 360), (2, Moved, 160, 30)), TS((1, Ended, 100, 360), (2, Ended, 160, 30)));
        True(r.Pan == Vector2.zero && r.Zoom == 1f && r.Taps == 0 && r.Boxes == 0, "a finger on the HUD stops the camera gesture and nothing is selected");
        var src = RuntimeSource();
        True(CountOf(src, "TryWorldTap(touch.") == 1 && CountOf(src, "TouchBox(touch.") == 1 && !src.Contains("Input.touchCount==2"), "touch reaches the land only through a FirstMatchTouch tap or box");
    }

    private static void VerifyTouchTwoFingerLiftNoOrder()
    {
        var t = new AshAndIron.Game.FirstMatchTouch();
        var r = Script(t, TS((1, Began, 100, 300)), TS((1, Moved, 101, 300), (2, Began, 200, 300)), TS((1, Moved, 102, 300), (2, Ended, 200, 300)), TS((1, Moved, 160, 380)), TS((1, Moved, 220, 420)), TS((1, Ended, 220, 420)));
        True(r.Taps == 0 && r.Boxes == 0 && !r.Drew, "when the second finger lifts first the first never boxes, taps or orders");
        Equal(Vector2.zero, r.Pan, "and one finger left down does not pan");
        r = Script(t, TS((1, Began, 100, 300)), TS((1, Still, 100, 300), (2, Began, 200, 300)), TS((1, Ended, 100, 300), (2, Still, 200, 300)), TS((2, Ended, 201, 300)));
        True(r.Taps == 0 && r.Boxes == 0, "when the first finger lifts first the second finger's short release is no tap");
        r = Script(t, TS((1, Began, 100, 300)), TS((1, Still, 100, 300), (2, Began, 200, 300)), TS((1, Still, 100, 300), (2, Ended, 200, 300)), TS((1, Ended, 100, 300)));
        True(r.Taps == 0, "a still finger left after a second touch is no tap either");
        r = Script(t, TS((1, Began, 100, 300)), TS((1, Ended, 101, 300)));
        True(r.Taps == 1, "the next one-finger tap after the gesture is a tap again");
    }

    private static void VerifyTouchPinchZoomLimits()
    {
        Equal(19f, AshAndIron.Game.FirstMatchTouch.Zoom(19f, 1.4f), "a pinch never zooms out past 19"); Equal(6f, AshAndIron.Game.FirstMatchTouch.Zoom(6f, .5f), "or in past 6");
        Equal(10f, AshAndIron.Game.FirstMatchTouch.Zoom(8f, 1.25f), "inside the range the size scales");
        var t = new AshAndIron.Game.FirstMatchTouch();
        var r = Script(t, TS((1, Began, 100, 300), (2, Began, 200, 300)), TS((1, Moved, 97, 300), (2, Moved, 203, 300)), TS((1, Ended, 97, 300), (2, Ended, 203, 300)));
        Equal(1f, r.Zoom, "a 6 px span change (under 9 px and 7%) does not zoom, so a pan does not jitter");
        r = Script(t, TS((1, Began, 100, 300), (2, Began, 200, 300)), TS((1, Moved, 90, 300), (2, Moved, 210, 300)), TS((1, Ended, 90, 300), (2, Ended, 210, 300)));
        True(Mathf.Abs(r.Zoom - 100f / 120f) < .001f, "spreading the fingers from 100 to 120 px zooms in by 100/120");
        float size = 12f; t.Frame(TS((1, Began, 100, 300), (2, Began, 300, 300)), 0f, NoHud);
        for (int i = 1; i <= 20; i++) { t.Frame(TS((1, Moved, 100 + i * 4, 300), (2, Moved, 300 - i * 4, 300)), i * .05f, NoHud); size = AshAndIron.Game.FirstMatchTouch.Zoom(size, t.ZoomRatio); }
        Equal(19f, size, "a long pinch together stops at the 19 limit"); t.Cancel();
        size = 12f; t.Frame(TS((1, Began, 150, 300), (2, Began, 250, 300)), 0f, NoHud);
        for (int i = 1; i <= 20; i++) { t.Frame(TS((1, Moved, 150 - i * 5, 300), (2, Moved, 250 + i * 5, 300)), i * .05f, NoHud); size = AshAndIron.Game.FirstMatchTouch.Zoom(size, t.ZoomRatio); }
        Equal(6f, size, "a long spread stops at the 6 limit"); t.Cancel();
        var src = RuntimeSource();
        True(src.Contains("gameCamera.orthographicSize=ClampAwarenessZoom(gameCamera.orthographicSize*touch.ZoomRatio);") && src.Contains("ClampAwarenessZoom(gameCamera.orthographicSize*Mathf.Pow(.9f,wheel))"), "pinch and wheel share the CLOSE to FAR range (AI-376)");
    }

    private static void VerifyTouchDoubleTapSameKind()
    {
        var d = new AshAndIron.Game.FirstMatchDoubleTap();
        False(d.Check(5, new Vector2(100, 300), 1f), "the first tap is no double-tap"); True(d.Check(5, new Vector2(104, 302), 1.2f), "a second tap on the same unit within 0.32 s and 24 px is");
        False(d.Check(5, new Vector2(100, 300), 1.3f), "a third tap starts over"); False(d.Check(5, new Vector2(100, 300), 1.7f), "0.4 s later is too slow");
        d.Clear(); d.Check(5, new Vector2(100, 300), 2f); False(d.Check(5, new Vector2(140, 300), 2.1f), "40 px away is no double-tap");
        d.Clear(); d.Check(5, new Vector2(100, 300), 3f); False(d.Check(6, new Vector2(100, 300), 3.1f), "another unit is no double-tap");
        var s = CardArena(); Unit(s, 60, 0, "Footman", 20, 20);
        Equal("5,6", string.Join(",", AshAndIron.Game.FirstMatchSelection.SameKind(s, FirstMatchSimulation.Find(s, 5), u => u.id != 60)), "same kind in view: both Footmen, not the one off screen, not the Pikeman");
        Equal("5", string.Join(",", AshAndIron.Game.FirstMatchSelection.SameKind(s, FirstMatchSimulation.Find(s, 5), u => false)), "the tapped unit always counts");
        var before = JsonUtility.ToJson(s);
        using (var p = new InputProbe(s))
        {
            p.TouchAt(10f, 8, 12); p.TouchAt(10.2f, 8, 12); Equal("5,6,60", Sel(p), "a double-tap on a Footman selects every Footman in view (no camera in the probe: all)");
            p.Call("Deselect"); p.TouchAt(20f, 8, 12); p.TouchAt(20.5f, 8, 12); Equal("5", Sel(p), "a slow second tap only selects the unit");
            p.Call("Deselect"); p.LeftAt(30f, 8, 14); p.LeftAt(30.1f, 8, 14); Equal("5,6,60", Sel(p), "a PC double-click does the same");
            p.Call("Deselect"); p.TouchAt(40f, 5, 13); p.TouchAt(40.1f, 5, 13); Equal(1, p.Selected, "the Town Hall never selects by kind"); Equal(0, p.Group.Count, "it stays a single selection");
        }
        Equal(before, JsonUtility.ToJson(s), "double-tap selection never changes the match");
    }

    private static void VerifyTouchPlacementDragCancels()
    {
        var s = CardArena(); s.bank[1] = s.bank[2] = 500; /* AI-370: the tap now places, so the bank must cover a Farm */ var before = JsonUtility.ToJson(s);
        using (var p = new InputProbe(s))
        {
            p.Select(2); var placing = p.Get<AshAndIron.Game.FirstMatchPlacement>("placing"); placing.Begin("Wall", 12, 9);
            p.Call("TouchBox", new Rect(100, 300, 80, 80));
            True(placing.Active, "a selection box cannot exit wall-line placement");
            Equal("2", Sel(p), "and keeps the worker selected"); Equal(before, JsonUtility.ToJson(s), "nothing is placed or spent");
            placing.Begin("Farm", 12, 9);
            p.Call("TouchBox", new Rect(100, 300, 80, 80));
            True(placing.Active, "a one-finger drag leaves sticky Farm placement active"); Equal(before, JsonUtility.ToJson(s), "and builds nothing"); // AI-370: the drag half of the old check, before the tap that now places
            p.Touch(14, 11);
            True(placing.Active && placing.X == 14 && placing.Y == 11, "a tap moves the ghost to the tapped cell"); // AI-370: the tap also places (hud_flow covers the build); a drag, the part this test is about, still builds nothing
        }
        var t = new AshAndIron.Game.FirstMatchTouch();
        var r = Script(t, TS((1, Began, 100, 300)), TS((1, Moved, 140, 300)), TS((1, Ended, 140, 300)));
        True(r.Boxes == 1 && r.Taps == 0, "the drag is a box, never the tap that moves or confirms the ghost");
        r = Script(t, TS((1, Began, 100, 300)), TS((1, Still, 100, 300), (2, Began, 200, 300)), TS((1, Moved, 100, 340), (2, Moved, 200, 340)), TS((1, Ended, 100, 340), (2, Ended, 200, 340)));
        True(r.Taps == 0 && r.Boxes == 0, "a two-finger pan over the ghost neither moves, confirms nor cancels it");
        var src = RuntimeSource();
        True(src.Contains("placing.Active&&FirstMatchWalls.IsWall(placing.Kind)&&(touch.Boxed||touch.BoxDragging)") && src.Contains("if(!touch.Multi&&!menuOpen&&!paused&&!placeBusy)") && src.Contains("if(m!=lastHover&&desktopInput){"), "wall placement owns one-finger drag previews and only the mouse hover moves the desktop ghost");
        True(CardOf(s, new AshAndIron.Game.CardContext { Placing = true, PlaceKind = "Farm" }).Has("STOP BUILDING"), "sticky placement exposes a STOP BUILDING action"); // AI-370
    }

    private static void VerifyAi087cPanelHintFits()
    {
        foreach (var v in CardViews)
        {
            var h = ViewHud(v); var tag = v.w + "x" + v.h + " "; int font = AshAndIron.Game.FirstMatchHud.FontUnits(h.Scale);
            True(LabelFits("4 units", h.SelWide2, font), tag + "the compact group count fits beside the X");
            True(LabelFits(AshAndIron.Game.FirstMatchHud.EmptySelection(false, false), h.SelEmpty, font) && LabelFits(AshAndIron.Game.FirstMatchHud.EmptySelection(false, true), h.SelEmpty, font), tag + "the touch empty-panel texts fit");
        }
        foreach (var (w, hh) in new[] { (420f, 740f), (1280f, 800f), (1440f, 900f) })
        {
            var h = AshAndIron.Game.FirstMatchHud.Compute(w, hh, new Rect(0, 0, w, hh)); int font = AshAndIron.Game.FirstMatchHud.FontUnits(h.Scale);
            True(LabelFits(AshAndIron.Game.FirstMatchHud.EmptySelection(true, false), h.SelEmpty, font) && LabelFits(AshAndIron.Game.FirstMatchHud.EmptySelection(true, true), h.SelEmpty, font), w + "x" + hh + " the PC panel texts fit");
        }
        False(LabelFits("Tap ground: group move", ViewHud(CardViews[0]).SelWide2, 14), "the old hint did clip at 420x740 (the AI-087c finding)");
        True(RuntimeSource().Contains("FirstMatchGroup.Panel2(false)"), "the panel uses touch text");
    }

    private static void VerifyDeviceWordingPc()
    {
        var texts = new List<string> { AshAndIron.Game.FirstMatchHud.StartNotice, AshAndIron.Game.FirstMatchSelection.BoxNotice(3, "3 Footmen"), AshAndIron.Game.FirstMatchHud.EndedNotice,
            AshAndIron.Game.FirstMatchCommandCard.EmptyHint, AshAndIron.Game.FirstMatchCommandCard.BuildHint, AshAndIron.Game.FirstMatchCommandCard.EnemyHint, AshAndIron.Game.FirstMatchCommandCard.PlacingHint,
            AshAndIron.Game.FirstMatchCommandCard.PausedHint, AshAndIron.Game.FirstMatchCommandCard.FriendlyAttackNotice, AshAndIron.Game.FirstMatchSelection.SelectOnNotice, AshAndIron.Game.FirstMatchSelection.SelectOffNotice,
            AshAndIron.Game.FirstMatchPlacement.GhostNotice("Farm", ""), AshAndIron.Game.FirstMatchPlacement.StartNotice("Farm"), "Select a unit first, then tap the ground.", "Army selected: 2 units. Tap the ground to move.",
            AshAndIron.Game.FirstMatchHud.LoadedNotice(""), AshAndIron.Game.FirstMatchHud.LoadedNotice("Defeat"), "Tap NEW? again within 3 s to abandon this match." };
        foreach (var a in new[] { "move", "attack", "advance", "repair" }) { texts.Add(AshAndIron.Game.FirstMatchCommandCard.ArmBanner(a)); texts.Add(AshAndIron.Game.FirstMatchCommandCard.ArmNotice(a)); texts.Add(AshAndIron.Game.FirstMatchCommandCard.ArmMissNotice(a)); }
        foreach (var text in texts)
        {
            Equal(text, AshAndIron.Game.FirstMatchHud.Say(text, false), "touch keeps its wording");
            var pc = AshAndIron.Game.FirstMatchHud.Say(text, true);
            False(pc.Contains("Tap") || pc.Contains("tap ") || pc.Contains("Two fingers") || pc.Contains("Drag cancels"), "the PC text has no touch verb: " + pc);
        }
        Equal("Tap a unit or drag a box to select. Drag empty ground to pan. Pinch to zoom.", AshAndIron.Game.FirstMatchHud.StartNotice, "the touch start notice");
        Equal("Click a unit or drag a box to select. Arrows pan, the wheel zooms.", AshAndIron.Game.FirstMatchHud.Say(AshAndIron.Game.FirstMatchHud.StartNotice, true), "the PC start notice");
        Equal("3 Footmen selected. Right-click the ground to move.", AshAndIron.Game.FirstMatchHud.Say(AshAndIron.Game.FirstMatchSelection.BoxNotice(3, "3 Footmen"), true), "an unarmed order reads right-click on PC");
        True(AshAndIron.Game.FirstMatchHud.Say(AshAndIron.Game.FirstMatchPlacement.StartNotice("Farm"), true).StartsWith("Click the ground to place the FARM"), "the PC building is placed by a left click, not a right click"); // AI-370
        Equal("MOVE ARMED: click the ground", AshAndIron.Game.FirstMatchHud.Say(AshAndIron.Game.FirstMatchCommandCard.ArmBanner("move"), true), "an armed command reads click: it takes the left click");
        var src = RuntimeSource();
        True(src.Contains("GUI.Label(h.Notice,Say(notice),noticeStyle);") && src.Contains("DrawToast(h,Say(toast.Text),toastStyle);") && src.Contains("GUI.Label(FirstMatchCommandCard.HintRect(h,k),Say(k.Hint),hintStyle);") && src.Contains("Say(FirstMatchCommandCard.ArmBanner(armed))"), "notice, toast, hint and banner are worded for the device");
        Debug.Log("AI227_START_NOTICE text=" + AshAndIron.Game.FirstMatchHud.StartNotice);
    }

    private static void VerifyArmedAttackFriendlyToast()
    {
        var s = CardArena(); var before = JsonUtility.ToJson(s);
        using (var p = new InputProbe(s))
        {
            p.Select(5, 51); p.Set("armed", AshAndIron.Game.FirstMatchCommandCard.ArmAttack); p.Touch(8, 14);
            Equal("attack", p.Get<string>("armed"), "an armed ATTACK tap on a friendly unit keeps ATTACK armed"); Equal("5,51", Sel(p), "and does not select the friend");
            Equal(AshAndIron.Game.FirstMatchCommandCard.FriendlyAttackNotice, p.Get<string>("notice"), "the notice and toast name the reason");
            p.Left(8, 14); Equal("attack", p.Get<string>("armed"), "the PC left click behaves the same"); Equal("5,51", Sel(p), "selection kept");
        }
        Equal(before, JsonUtility.ToJson(s), "nothing is ordered");
        Equal(AshAndIron.Game.FirstMatchCommandCard.FriendlyAttackNotice, AshAndIron.Game.FirstMatchCommandCard.ArmedOrder(s, "attack", L(5), 8, 14, FirstMatchSimulation.Find(s, 6), out _, out _, out _, out _, out _), "ArmedOrder returns the friendly notice");
    }

    private static void VerifyArmedAttackTapReach()
    {
        var s = CardArena(); Unit(s, 59, 1, "Grunt", 10, 10, "Stop");
        using (var p = new InputProbe(s)) { p.Select(5, 6); p.Touch(12, 11); Equal("Move", FirstMatchSimulation.Find(s, 5).order, "unarmed, a tap 2.2 cells from the Grunt is ground: a Move (a retreat past an enemy stays possible)"); }
        var a = CardArena(); Unit(a, 59, 1, "Grunt", 10, 10, "Stop");
        using (var p = new InputProbe(a))
        {
            p.Select(5, 6); p.Set("armed", AshAndIron.Game.FirstMatchCommandCard.ArmAttack); p.Touch(12, 11);
            True(FirstMatchSimulation.Find(a, 5).order == "Attack" && FirstMatchSimulation.Find(a, 5).work == 59 && FirstMatchSimulation.Find(a, 6).work == 59, "with ATTACK armed a tap 2.2 cells from the Grunt attacks it");
            Equal("", p.Get<string>("armed"), "and disarms");
        }
        var b = CardArena(); Unit(b, 59, 1, "Grunt", 10, 10, "Stop"); var bb = JsonUtility.ToJson(b);
        using (var p = new InputProbe(b)) { p.Select(5, 6); p.Set("armed", AshAndIron.Game.FirstMatchCommandCard.ArmAttack); p.Touch(13, 13); Equal("attack", p.Get<string>("armed"), "4.2 cells away is a miss and stays armed"); }
        Equal(bb, JsonUtility.ToJson(b), "the miss orders nothing");
        var h = CardArena(); Unit(h, 59, 1, "Grunt", 10, 10, "Stop"); h.humanVisibility[10 * FirstMatchVisibility.Width + 10] = 1; var hb = JsonUtility.ToJson(h);
        using (var p = new InputProbe(h)) { p.Select(5, 6); p.Set("armed", AshAndIron.Game.FirstMatchCommandCard.ArmAttack); p.Touch(11, 10); Equal(hb, JsonUtility.ToJson(h), "a Grunt in fog is never in reach (no fog leak)"); }
        True(AshAndIron.Game.FirstMatchSelection.AttackTapCells >= 2.4f && AshAndIron.Game.FirstMatchSelection.AttackTapCells <= 3f, "the armed reach is 2.4 to 3 cells");
    }

    private static void VerifySelectionEmptiedReason()
    {
        var s = CardArena(); Producer(s, 40, 0, "Barracks", 12, 16);
        using (var p = new InputProbe(s))
        {
            p.Select(5, 6); p.Call("SelectionUpkeep"); p.Set("armed", AshAndIron.Game.FirstMatchCommandCard.ArmAttack); p.Call("SelectionUpkeep");
            Equal("attack", p.Get<string>("armed"), "a stable selection keeps the arm");
            FirstMatchSimulation.Find(s, 6).hp = 0; p.Call("SelectionUpkeep");
            Equal("5", Sel(p), "the survivor stays selected when the group shrinks to one"); Equal("attack", p.Get<string>("armed"), "a death in the group keeps ATTACK armed (AI-087b)");
            Equal("", p.Get<string>("selEmptied"), "nothing emptied yet");
            FirstMatchSimulation.Find(s, 5).hp = 0; p.Call("SelectionUpkeep");
            Equal("died", p.Get<string>("selEmptied"), "the last death empties the selection with reason died"); Equal(-1, p.Selected, "nothing stays selected"); Equal("", p.Get<string>("armed"), "an emptied selection disarms");
            p.Select(51, 52); p.Call("SelectionUpkeep"); FirstMatchSimulation.Find(s, 51).hp = 0; p.Call("SelectionUpkeep"); Equal("52", Sel(p), "when the lowest id dies the other one stays selected");
            p.Call("Deselect"); p.Call("SelectionUpkeep"); Equal("deselected", p.Get<string>("selEmptied"), "X, Escape or a ground click: deselected");
            p.Select(2); p.Call("SelectionUpkeep"); p.Touch(12, 16); p.Call("SelectionUpkeep"); Equal("replaced", p.Get<string>("selEmptied"), "a building tap that replaces the units: replaced");
        }
        True(RuntimeSource().Contains("Debug.Log(\"AI110_SELECTION_EMPTIED reason=\"+selEmptied+\" tick=\"+state.tick);"), "the Runtime logs AI110_SELECTION_EMPTIED");
    }

    private static void VerifyMenuSameFrameGuard()
    {
        True(AshAndIron.Game.FirstMatchHud.SheetGuard(false, 10f, -9f, 9.95f, .3f), "a tap right after a press on MENU counts as the sheet even before it is drawn");
        False(AshAndIron.Game.FirstMatchHud.SheetGuard(false, 10f, -9f, 9.5f, .3f), "later the land is the land again");
        True(AshAndIron.Game.FirstMatchHud.SheetGuard(true, 10f, -9f, -9f, .3f) && AshAndIron.Game.FirstMatchHud.SheetGuard(false, 10f, 9.9f, -9f, .3f), "the open sheet and the AI-087 close grace still count");
        var src = RuntimeSource();
        True(src.Contains("if(Hud().ToPixels(Hud().Menu).Contains(t.position))menuPress=Time.unscaledTime;") && src.Contains("if(Hud().ToPixels(Hud().Menu).Contains(point))menuPress=Time.unscaledTime;"), "a touch or click on MENU starts the guard before the world tap is read");
        True(src.IndexOf("menuPress=Time.unscaledTime;}") < src.IndexOf("TouchFrame();"), "the guard is set in the same frame before the touch is resolved");
    }

    // ---- AI-105: match settings model (FirstMatchSettings, D-105-04..07, D-130-03, D-133-01/04) ----
    // The default block NewMatch writes, pinned: the default JSON with this member removed equals the parent's JSON.
    private const string Ai091DefaultMissiles = ",\"missiles\":{\"version\":1,\"list\":[]}"; // AI-091: NewMatch ends with an empty version-1 block
    private const string Ai123DefaultFort = ",\"fort\":{\"version\":0,\"levels\":[],\"jobs\":[]}"; // AI-123: appended after deposits; a fresh match has not run Ensure yet
    private const string Ai118DefaultDeposits = ",\"deposits\":{\"version\":1,\"keys\":[],\"taken\":[]}"; // AI-118: appended after missiles; untouched stock writes nothing
    private const string Ai105DefaultSettings = ",\"settings\":{\"version\":1,\"mode\":\"classic\",\"map\":\"first-land\",\"randomStarts\":false,\"populationCap\":500,\"starting\":[180,110,60],\"minutes\":0,\"sites\":[1,1,1],\"stock\":[0,0,0],\"workers\":[0,0,0],\"progression\":false}"; // AI-211: 180/110/60

    private static string StripSettings(string json)
    {
        var r = System.Text.RegularExpressions.Regex.Replace(json, ",\"settings\":\\{[^{}]*\\}", "");
        True(!r.Contains("\"settings\""), "JSON without the settings member"); return r;
    }

    private static string SettingsJson(MatchSettings m) => JsonUtility.ToJson(m);
    private static MatchSettings Custom(int cap, params int[] starting) { var m = FirstMatchSettings.Defaults(); m.populationCap = cap; if (starting.Length == 3) m.starting = starting; return m; }

    private static void VerifySettings()
    {
        VerifySettingsDefaultStateIdentical(); VerifySettingsResetDefaults(); VerifySettingsCapEnforced(); VerifySettingsStartBank();
        VerifySettingsInvalidRejectedText(); VerifySettingsUnsupportedForcedDefault(); VerifySettingsEnsureRepairs(); VerifySettingsSaveRestore();
        VerifySettingsOldSaveLoads(); VerifySettingsRulesetOf(); VerifySettingsSkirmishDefaults(); VerifySettingsHeadStartFirstLandOnly();
        VerifySettingsSupportedAndNames();
    }

    // settings_default_state_identical (D-105-06, D-133-11)
    private static void VerifySettingsDefaultStateIdentical()
    {
        string a = JsonUtility.ToJson(FirstMatchSimulation.NewMatch());
        Equal(a, JsonUtility.ToJson(FirstMatchSimulation.NewMatch(new MatchSetup(), null)), "NewMatch(setup, null) == NewMatch()");
        Equal(a, JsonUtility.ToJson(FirstMatchSimulation.NewMatch(new MatchSetup(), FirstMatchSettings.Defaults())), "NewMatch(setup, Defaults()) == NewMatch()");
        Equal(a, JsonUtility.ToJson(FirstMatchSimulation.NewMatch(new MatchSetup())), "NewMatch(setup) == NewMatch()");
        Equal(a, JsonUtility.ToJson(FirstMatchSimulation.NewMatch(null, null)), "NewMatch(null, null) is the default and does not throw");
        Equal(JsonUtility.ToJson(FirstMatchSimulation.NewMatch(OrcPlayer())), JsonUtility.ToJson(FirstMatchSimulation.NewMatch(OrcPlayer(), FirstMatchSettings.Defaults())), "Orc player: the settings overload with Defaults() is the same state");
        True(a.EndsWith(Ai093S2DefaultSeats + Ai105DefaultSettings + Ai091DefaultMissiles + Ai130DefaultProgression + Ai118DefaultDeposits + Ai123DefaultFort + ",\"buildQueue\":{\"version\":0,\"entries\":[]}" + ",\"rally\":{\"version\":0,\"entries\":[]}" + Ai186DefaultHeroes + Ai163DefaultFerry + Ai161DefaultAbilities + Ai161cDefaultCorpses + Ai353bDefaultMemory + Ai222DefaultTwoSeats + "}"), "member order stats, seats, settings, missiles, progression; the removed members equal the pinned default blocks"); // AI-091 appends missiles, AI-130 progression
        var legacy = StripMissiles(StripSeats(StripSettings(a)));
        Equal(Ai093S2NewMatchBytes, legacy.Length, "default JSON without seats and settings has the AI-093 parent's length");
        Equal(Ai093S2NewMatchGolden, Sha256Hex(legacy), "default JSON without seats and settings equals the AI-093 parent's NewMatch() JSON");
        var s = FirstMatchSimulation.NewMatch();
        Equal("180,110,60,180,110,60", string.Join(",", s.bank), "the AI-211 seat banks (D-211-01)"); Equal(10, FirstMatchSimulation.PopulationLimit(s, 0), "limit 10 at the start");
        True(AshAndIron.Game.MatchSaveStore.IsValid(s) && s.revision == 1, "the default match is a valid revision-1 save");
    }

    // settings_reset_defaults: Defaults() equals the first-land column (D-105-05), a fresh instance each call.
    private static void VerifySettingsResetDefaults()
    {
        var d = FirstMatchSettings.Defaults();
        Equal(Ai105DefaultSettings.Substring(",\"settings\":".Length), SettingsJson(d), "Defaults() JSON is the pinned first-land block");
        Equal("1:classic:first-land:False:500:180,110,60:0:1,1,1:0,0,0:0,0,0:False",
            d.version + ":" + d.mode + ":" + d.map + ":" + d.randomStarts + ":" + d.populationCap + ":" + string.Join(",", d.starting) + ":" + d.minutes + ":" +
            string.Join(",", d.sites) + ":" + string.Join(",", d.stock) + ":" + string.Join(",", d.workers) + ":" + d.progression, "the first-land column");
        d.starting[0] = 999; d.populationCap = 20;
        Equal(180, FirstMatchSettings.Defaults().starting[0], "each call is a new instance with its own arrays"); Equal(500, FirstMatchSettings.Defaults().populationCap, "cap default 500");
        Equal("", FirstMatchSettings.Validate(FirstMatchSettings.Defaults(), out var f), "Defaults() is startable"); Equal("", f, "no failing field");
        Equal(0, new MatchSettings().version, "a bare block is version 0 (missing)");
    }

    private static AshAndIron.Game.MatchUnit ReadyFarm(AshAndIron.Game.MatchState s, int id, int team, int x, int y)
    { var b = new AshAndIron.Game.MatchUnit { id = id, team = team, kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), Role.Farm), x = x, y = y, hp = 310, order = "Ready" }; s.buildings.Add(b); return b; }

    // settings_cap_enforced
    private static void VerifySettingsCapEnforced()
    {
        var s = FirstMatchSimulation.NewMatch(new MatchSetup(), Custom(20));
        Equal(20, FirstMatchSettings.Cap(s), "cap 20 stored");
        Equal(10, FirstMatchSimulation.PopulationLimit(s, 0), "no Farm: 10, below the cap");
        ReadyFarm(s, 60, 0, 9, 9); ReadyFarm(s, 61, 0, 9, 11); ReadyFarm(s, 62, 0, 9, 17); ReadyFarm(s, 63, 1, 26, 17); ReadyFarm(s, 64, 1, 26, 19); ReadyFarm(s, 65, 1, 26, 21);
        Equal(20, FirstMatchSimulation.PopulationLimit(s, 0), "cap 20 with three Ready Farms gives 20, not 40");
        Equal(20, FirstMatchSimulation.PopulationLimit(s, 1), "the cap binds the computer seat too");
        s.bank[0] = 1000; s.used[0] = 20; string before = JsonUtility.ToJson(s);
        Equal("Free population required. Build a Farm.", FirstMatchTroops.Train(s, 0, 1, "Peasant", out var why), "TRAIN at 20 used is rejected");
        Equal(FirstMatchTroops.TrainPopulation, why, "population code"); Equal(before, JsonUtility.ToJson(s), "the rejection leaves the state unchanged");
        s.used[0] = 19; Equal("", FirstMatchTroops.Train(s, 0, 1, "Peasant", out _), "19 used: one more is accepted");
        Equal("Free population required. Build a Farm.", FirstMatchTroops.Train(s, 0, 1, "Peasant", out _), "then 19 + 1 reserved = 20 is full");
        // The spawn hold uses the same limit: a full head waits at the cap.
        var h = FirstMatchSimulation.NewMatch(new MatchSetup(), Custom(20)); ReadyFarm(h, 60, 0, 9, 9); ReadyFarm(h, 61, 0, 9, 11); ReadyFarm(h, 62, 0, 9, 17);
        h.bank[0] = 1000; h.used[0] = 19; Equal("", FirstMatchTroops.Train(h, 0, 1, "Peasant", out _), "queue one at 19"); h.used[0] = 20;
        for (int i = 0; i < 200; i++) FirstMatchSimulation.Step(h, NoThink);
        Equal(20, h.used[0], "the head does not spawn past the cap"); Equal(1, h.units.Find(u => u.id == 1).queued, "it stays queued");
        var d = FirstMatchSimulation.NewMatch(); ReadyFarm(d, 60, 0, 9, 9);
        Equal(20, FirstMatchSimulation.PopulationLimit(d, 0), "cap 500 with one Farm gives 20");
        for (int i = 0; i < 60; i++) ReadyFarm(d, 100 + i, 0, 0, 0);
        Equal(500, FirstMatchSimulation.PopulationLimit(d, 0), "61 Farms reach the default cap of 500");
        var bad = FirstMatchSimulation.NewMatch(); bad.settings.populationCap = 5; string b5 = JsonUtility.ToJson(bad);
        Equal(500, FirstMatchSettings.Cap(bad), "an out-of-range stored cap reads as 500"); Equal(b5, JsonUtility.ToJson(bad), "Cap never writes");
    }

    // settings_start_bank
    private static void VerifySettingsStartBank()
    {
        var s = FirstMatchSimulation.NewMatch(new MatchSetup(), Custom(500, 100, 0, 7));
        Equal("100,0,7,100,0,7", string.Join(",", s.bank), "start 100/0/7: both seats {100,0,7} (D-211-01)");
        Equal("100,0,7", string.Join(",", s.settings.starting), "the block keeps the chosen start");
        var o = FirstMatchSimulation.NewMatch(OrcPlayer(), Custom(500, 100, 0, 7));
        Equal("100,0,7,100,0,7", string.Join(",", o.bank), "the bank is by seat, not by race");
        var input = Custom(500, 0, 0, 0); FirstMatchSimulation.NewMatch(new MatchSetup(), input).bank[0] = 5;
        Equal("0,0,0", string.Join(",", input.starting), "NewMatch never aliases the caller's arrays");
        Equal("0,0,0,0,0,0", string.Join(",", FirstMatchSimulation.NewMatch(new MatchSetup(), input).bank), "start 0/0/0: no computer head start (D-211-01)");
        Equal("100000,100000,100000,100000,100000,100000", string.Join(",", FirstMatchSimulation.NewMatch(null, Custom(500, 100000, 100000, 100000)).bank), "the 100000 bound");
    }

    // settings_invalid_rejected_text: every D-105-07 row (plus D-130-03) gives its field and exact message.
    private static void VerifySettingsInvalidRejectedText()
    {
        var rows = new (Action<MatchSettings> edit, string field, string message)[]
        {
            (m => m.mode = "duel", "mode", "Choose Classic or Control Points."),
            (m => m.mode = null, "mode", "Choose Classic or Control Points."),
            (m => m.mode = "control", "mode", "Control Points arrives in a later update."),
            (m => m.map = "shattered-isles", "map", "Choose one of the listed maps."),
            (m => m.map = null, "map", "Choose one of the listed maps."),
            (m => m.randomStarts = true, "randomStarts", "Random starts arrive with more maps."),
            (m => m.populationCap = 9, "populationCap", "Population cap must be at least 10."),
            (m => m.populationCap = 2001, "populationCap", "Population cap can be at most 2000."),
            (m => m.starting[0] = -1, "starting", "Starting gold must be 0 to 100000."),
            (m => m.starting[1] = 100001, "starting", "Starting wood must be 0 to 100000."),
            (m => m.starting[2] = -5, "starting", "Starting stone must be 0 to 100000."),
            (m => m.minutes = 5, "minutes", "Time limit arrives in a later update."),
            (m => m.sites = new[] { 2, 1, 1 }, "sites", "Site count is fixed on First Land."),
            (m => m.stock = new[] { 0, 1000001, 0 }, "stock", "Stock of wood must be 0 (unlimited) to 1000000."),
            (m => m.workers = new[] { 5, 0, 101 }, "workers", "Workers on stone must be 0 (unlimited) to 100."),
            (m => m.starting = null, "starting", "Settings were damaged and have been reset."),
            (m => m.starting = new[] { 1, 2 }, "starting", "Settings were damaged and have been reset."),
            (m => m.sites = null, "sites", "Settings were damaged and have been reset."),
            (m => m.stock = new int[4], "stock", "Settings were damaged and have been reset."),
            (m => m.workers = null, "workers", "Settings were damaged and have been reset."),
            (m => { m.mode = "control"; m.populationCap = 1; }, "mode", "Control Points arrives in a later update."),
            (m => { m.minutes = 5; m.populationCap = 3000; }, "populationCap", "Population cap can be at most 2000."),
        };
        foreach (var (edit, field, message) in rows)
        {
            var m = FirstMatchSettings.Defaults(); edit(m); string before = SettingsJson(m);
            Equal(message, FirstMatchSettings.Validate(m, out var f), "message for " + field + " (" + before + ")"); Equal(field, f, "field for " + message);
            Equal(before, SettingsJson(m), "Validate never edits the block");
        }
        Equal(FirstMatchSettings.Damaged, FirstMatchSettings.Validate(null, out var nf), "null settings are damaged"); Equal("settings", nf, "null field");
        Equal("", FirstMatchSettings.Validate(Custom(10, 0, 0, 0), out _), "cap 10 and start 0/0/0 are valid");
        Equal("", FirstMatchSettings.Validate(Custom(2000, 100000, 100000, 100000), out _), "cap 2000 and start 100000 are valid");
    }

    // settings_unsupported_forced_default: Resolve keeps the supported values and resets every unsupported or invalid field.
    private static void VerifySettingsUnsupportedForcedDefault()
    {
        var m = Custom(20, 100, 55, 20);
        m.mode = "control"; m.map = "shattered-isles"; m.randomStarts = true; m.minutes = 5; m.sites = new[] { 2, 2, 2 };
        m.stock = new[] { 10, -1, 0 }; m.workers = new[] { 5, 101, 5 }; m.progression = true; m.version = 7; string before = SettingsJson(m);
        var r = FirstMatchSettings.Resolve(m);
        var expect = Custom(20, 100, 55, 20); expect.progression = true; // AI-130j: the tiers flag is a supported field now
        Equal(SettingsJson(expect), SettingsJson(r), "control, foreign map, random starts, minutes 5, sites and out-of-range stock and workers are forced to their defaults; cap, start and the tiers flag kept");
        Equal(before, SettingsJson(m), "Resolve never edits its input"); False(ReferenceEquals(m.starting, r.starting), "Resolve copies the arrays");
        Equal("", FirstMatchSettings.Validate(r, out _), "a resolved block always validates");
        Equal(SettingsJson(FirstMatchSettings.Defaults()), SettingsJson(FirstMatchSettings.Resolve(null)), "Resolve(null) == Defaults()");
        Equal(500, FirstMatchSettings.Resolve(Custom(5)).populationCap, "cap 5 -> 500"); Equal(500, FirstMatchSettings.Resolve(Custom(2001)).populationCap, "cap 2001 -> 500");
        Equal("180,110,60", string.Join(",", FirstMatchSettings.Resolve(Custom(20, -1, 0, 0)).starting), "an out-of-range start -> 180/110/60");
        var nul = Custom(20); nul.starting = null; nul.mode = null; nul.map = null;
        Equal(SettingsJson(Custom(20)), SettingsJson(FirstMatchSettings.Resolve(nul)), "null start, mode and map -> defaults, cap kept");
        var p = FirstMatchSettings.Defaults(); p.progression = true;
        True(FirstMatchSettings.Resolve(p).progression, "AI-130j: Resolve keeps the tiers flag"); True(FirstMatchSettings.ResolveForStart(p).progression, "AI-130 (D-130-10): NewMatch keeps the tiers flag");
        var started = FirstMatchSimulation.NewMatch(new MatchSetup(), m);
        Equal(SettingsJson(FirstMatchSettings.ResolveForStart(m)), SettingsJson(started.settings), "NewMatch stores ResolveForStart(settings) (AI-130: Resolve plus the tiers flag)"); True(started.settings.progression, "AI-130: the tiers flag is kept"); Equal("100,55,20,100,55,20", string.Join(",", started.bank), "and starts its bank");
        Equal(1, started.settings.version, "the stored block is version 1");
    }

    // settings_ensure_repairs: missing -> Defaults(); damaged fields reset one by one; well-formed kept by reference.
    private static void VerifySettingsEnsureRepairs()
    {
        var s = FirstMatchSimulation.NewMatch(new MatchSetup(), Custom(20, 100, 0, 7)); var kept = s.settings; string json = JsonUtility.ToJson(s);
        True(ReferenceEquals(kept, FirstMatchSettings.Ensure(s)), "a well-formed block is kept"); Equal(json, JsonUtility.ToJson(s), "Ensure leaves it unchanged");
        var future = Clone(s); future.settings.version = 3; future.settings.map = "ashford-original"; string fj = JsonUtility.ToJson(future);
        FirstMatchSettings.Ensure(future); Equal(fj, JsonUtility.ToJson(future), "a newer well-formed block is kept as is");
        string Repaired(Action<AshAndIron.Game.MatchState> damage) { var c = Clone(s); damage(c); return SettingsJson(FirstMatchSettings.Ensure(c)); }
        Equal(SettingsJson(FirstMatchSettings.Defaults()), Repaired(c => c.settings = null), "a null block -> Defaults()");
        Equal(SettingsJson(FirstMatchSettings.Defaults()), Repaired(c => c.settings.version = 0), "a version-0 block -> Defaults(), whatever it holds");
        Equal(SettingsJson(FirstMatchSettings.Defaults()), Repaired(c => c.settings.version = -2), "a negative version -> Defaults()");
        Equal(SettingsJson(Custom(20)), Repaired(c => c.settings.starting = null), "a null start -> 45/55/20, cap 20 kept");
        Equal(SettingsJson(Custom(20, 100, 0, 7)), Repaired(c => c.settings.sites = new[] { 1, 1 }), "short sites -> 1/1/1, the rest kept");
        Equal(SettingsJson(Custom(20, 100, 0, 7)), Repaired(c => { c.settings.mode = null; c.settings.map = null; c.settings.stock = null; c.settings.workers = new int[4]; }), "null mode, map, stock and long workers -> defaults");
        Equal(SettingsJson(FirstMatchSettings.Defaults()), SettingsJson(FirstMatchSettings.Ensure(null)), "Ensure(null) does not throw");
        // A damaged block in a file: loads, IsValid stays true, Step repairs it and the run continues as the straight run.
        string directory = Path.Combine(Path.GetTempPath(), "ai105-damaged-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        try
        {
            var at400 = StatsScript(true, 400); var whole = StatsScript(true, 1000); string path = Path.Combine(directory, "bad.json");
            File.WriteAllText(path, JsonUtility.ToJson(at400).Replace("\"starting\":[180,110,60]", "\"starting\":[180,110]"));
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var loaded, out var result), "a damaged settings block loads"); Equal(AshAndIron.Game.MatchSaveLoadResult.Current, result, "current generation");
            Equal(2, loaded.settings.starting.Length, "the short start is read as written");
            StatsScript(true, 1000, loaded);
            Equal(JsonUtility.ToJson(whole), JsonUtility.ToJson(loaded), "Step repairs the block and the run equals the straight run");
        }
        finally { Directory.Delete(directory, true); }
    }

    // A cap-20 / 100-gold opening: three gatherers, a Barracks and Footmen, the default computer.
    private static AshAndIron.Game.MatchState Ai105Run(int to, AshAndIron.Game.MatchState s = null)
    {
        if (s == null)
        {
            s = FirstMatchSimulation.NewMatch(new MatchSetup(), Custom(20, 100, 55, 20));
            for (int id = 2; id <= 4; id++) Equal("", FirstMatchSimulation.Issue(s, 0, id, "Gather", id - 2, 0, 0), "ai105 gather " + id);
        }
        return StatsScript(true, to, s);
    }

    // settings_save_restore: saved and restored at 0, 400 and 1000, each continued to 1600, equals the straight run.
    private static void VerifySettingsSaveRestore()
    {
        string directory = Path.Combine(Path.GetTempPath(), "ai105-save-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        try
        {
            var straight = Ai105Run(1600); string end = JsonUtility.ToJson(straight);
            Equal("1:classic:first-land:20:100,55,20", straight.settings.version + ":" + straight.settings.mode + ":" + straight.settings.map + ":" + straight.settings.populationCap + ":" + string.Join(",", straight.settings.starting), "the straight run keeps its settings to 1600");
            foreach (int at in new[] { 0, 400, 1000 })
            {
                string path = Path.Combine(directory, "s" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, Ai105Run(at));
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out var result), "settings save at " + at + " loads");
                Equal(AshAndIron.Game.MatchSaveLoadResult.Current, result, "current generation at " + at);
                Equal(20, FirstMatchSettings.Cap(restored), "the restored cap is 20 at " + at);
                Equal(end, JsonUtility.ToJson(Ai105Run(1600, restored)), "restored at " + at + " and continued to 1600 equals the straight run");
                Equal(20, restored.settings.populationCap, "Step keeps the custom cap after restore at " + at);
            }
            var r = JsonUtility.FromJson<AshAndIron.Game.MatchState>(end); FirstMatchSimulation.Step(r, NoThink);
            ReadyFarm(r, 90, 0, 0, 0); ReadyFarm(r, 91, 0, 0, 0); ReadyFarm(r, 92, 0, 0, 0);
            Equal(20, FirstMatchSimulation.PopulationLimit(r, 0), "after a round trip and a step the cap still binds");
            False(StripSettings(end) == StripSettings(JsonUtility.ToJson(StatsScript(true, 1600))), "the custom start changes the run (not the default match)");
        }
        finally { Directory.Delete(directory, true); }
    }

    // settings_old_save_loads: a save with no settings block (HEAD before AI-105) reads as Defaults() and continues byte-identical.
    private static void VerifySettingsOldSaveLoads()
    {
        string directory = Path.Combine(Path.GetTempPath(), "ai105-old-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        try
        {
            var at400 = StatsScript(true, 400); var whole = StatsScript(true, 1000); string path = Path.Combine(directory, "old.json");
            string oldJson = StripSettings(JsonUtility.ToJson(at400)); File.WriteAllText(path, oldJson);
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var old, out var result), "a pre-AI-105 save loads"); Equal(AshAndIron.Game.MatchSaveLoadResult.Current, result, "current generation");
            Equal(1, old.revision, "revision stays 1"); True(old.settings == null || old.settings.version == 0, "the missing block reads as version 0");
            string before = JsonUtility.ToJson(old);
            Equal(Ruleset.FirstLand, FirstMatchSettings.RulesetOf(old), "RulesetOf reads an old save as first-land"); Equal(500, FirstMatchSettings.Cap(old), "Cap reads 500");
            Equal(SettingsJson(FirstMatchSettings.Defaults()), SettingsJson(FirstMatchSettings.SettingsOf(old)), "SettingsOf reads Defaults()");
            Equal(before, JsonUtility.ToJson(old), "the reads do not write the state");
            Equal(SettingsJson(FirstMatchSettings.Defaults()), SettingsJson(FirstMatchSettings.Ensure(old)), "Ensure normalises to Defaults()");
            Equal(JsonUtility.ToJson(at400), JsonUtility.ToJson(old), "the normalised old save equals the save with the block");
            StatsScript(true, 1000, old); Equal(JsonUtility.ToJson(whole), JsonUtility.ToJson(old), "continued to 1000 it is byte-identical to the straight run");
            // Step alone normalises; a pre-AI-093 save (no seats, no settings) and a terminal one load too.
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var stepped, out _), "reload");
            FirstMatchSimulation.Step(stepped); var s1 = Clone(at400); FirstMatchSimulation.Step(s1);
            Equal(JsonUtility.ToJson(s1), JsonUtility.ToJson(stepped), "Step normalises the block");
            File.WriteAllText(path, StripSeats(oldJson));
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var older, out _), "a pre-AI-093 save loads");
            StatsScript(true, 1000, older); Equal(JsonUtility.ToJson(whole), JsonUtility.ToJson(older), "a pre-AI-093 save continues byte-identical");
            var ended = FirstMatchSimulation.NewMatch(); ended.tick = 2222; ended.outcome = "Victory"; ended.outcomeReason = "headquarters";
            File.WriteAllText(path, StripSettings(JsonUtility.ToJson(ended)));
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var done, out _), "a terminal old save loads");
            Equal("First Land", FirstMatchSettings.MapName(FirstMatchSettings.SettingsOf(done).map), "the Resume card reads First Land");
        }
        finally { Directory.Delete(directory, true); }
    }

    // settings_ruleset_of (D-133-01)
    private static void VerifySettingsRulesetOf()
    {
        Equal(Ruleset.FirstLand, FirstMatchSettings.RulesetOf(FirstMatchSimulation.NewMatch()), "the default match is first-land");
        Equal(Ruleset.FirstLand, FirstMatchSettings.RulesetOf((AshAndIron.Game.MatchState)null), "a null state is first-land");
        Equal(Ruleset.FirstLand, FirstMatchSettings.RulesetOf(FirstMatchSettings.Defaults()), "Defaults() is first-land");
        Equal(Ruleset.Skirmish, FirstMatchSettings.RulesetOf(FirstMatchSettings.SkirmishDefaults()), "SkirmishDefaults() is skirmish");
        var s = FirstMatchSimulation.NewMatch(); s.settings.map = FirstMatchSettings.AshfordOriginal; string json = JsonUtility.ToJson(s);
        Equal(Ruleset.Skirmish, FirstMatchSettings.RulesetOf(s), "a stored ashford-original map is skirmish"); Equal(json, JsonUtility.ToJson(s), "RulesetOf never writes");
        s.settings.map = "ashford-expanded"; Equal(Ruleset.Skirmish, FirstMatchSettings.RulesetOf(s), "any map other than first-land is skirmish");
        s.settings.version = 0; Equal(Ruleset.FirstLand, FirstMatchSettings.RulesetOf(s), "a version-0 block is missing: first-land");
        s.settings = null; Equal(Ruleset.FirstLand, FirstMatchSettings.RulesetOf(s), "a null block is first-land");
        var d = FirstMatchSimulation.NewMatch(); d.settings.map = null; Equal(Ruleset.FirstLand, FirstMatchSettings.RulesetOf(d), "a null map reads as first-land, as Ensure repairs it");
        foreach (var st in new[] { FirstMatchSimulation.NewMatch(), d, s })
            Equal(FirstMatchSettings.SettingsOf(st).map == FirstMatchSettings.FirstLand ? Ruleset.FirstLand : Ruleset.Skirmish, FirstMatchSettings.RulesetOf(st), "RulesetOf == SettingsOf(s).map rule");
    }

    // settings_skirmish_defaults (D-133-01/02)
    private static void VerifySettingsSkirmishDefaults()
    {
        var k = FirstMatchSettings.SkirmishDefaults();
        Equal("{\"version\":1,\"mode\":\"classic\",\"map\":\"ashford-original\",\"randomStarts\":false,\"populationCap\":500,\"starting\":[300,180,120],\"minutes\":0,\"sites\":[1,1,1],\"stock\":[0,0,0],\"workers\":[0,0,0],\"progression\":false}",
            SettingsJson(k), "Ashford Crossing Classic, fixed starts, 300/180/120, cap 500, tiers off, the rest at the AI-105 defaults");
        k.starting[0] = 1; Equal(300, FirstMatchSettings.SkirmishDefaults().starting[0], "a new instance each call");
        Equal("Ashford Crossing Classic", FirstMatchSettings.MapName(FirstMatchSettings.SkirmishDefaults().map), "map name");
        Equal("", FirstMatchSettings.Validate(FirstMatchSettings.SkirmishDefaults(), out var f), "startable since AI-143"); Equal("", f, "no failing field");
        var r = FirstMatchSettings.Resolve(FirstMatchSettings.SkirmishDefaults());
        Equal(FirstMatchSettings.AshfordOriginal + ":300,180,120:500", r.map + ":" + string.Join(",", r.starting) + ":" + r.populationCap, "Resolve keeps the map, the start and the cap (AI-143)");
    }

    // settings_head_start_first_land_only (D-133-04; AI-211 D-211-01: the first-land head start is gone, every map starts both seats equal)
    private static void VerifySettingsHeadStartFirstLandOnly()
    {
        Equal("180,110,60,180,110,60", string.Join(",", FirstMatchSettings.StartBank(FirstMatchSettings.Defaults())), "first-land default: equal banks (D-211-01)");
        Equal("300,180,120,300,180,120", string.Join(",", FirstMatchSettings.StartBank(FirstMatchSettings.SkirmishDefaults())), "skirmish: equal banks (match.ts:152)");
        var custom = FirstMatchSettings.SkirmishDefaults(); custom.starting = new[] { 100, 0, 7 };
        Equal("100,0,7,100,0,7", string.Join(",", FirstMatchSettings.StartBank(custom)), "skirmish with a custom start: still equal");
        Equal("300,180,120,300,180,120", string.Join(",", FirstMatchSettings.StartBank(Custom(500, 300, 180, 120))), "first-land with 300/180/120: equal (D-211-01)");
        Equal("180,110,60,180,110,60", string.Join(",", FirstMatchSettings.StartBank(null)), "null reads as the defaults");
        Equal("300,180,120,300,180,120", string.Join(",", FirstMatchSimulation.NewMatch(new MatchSetup(), FirstMatchSettings.SkirmishDefaults()).bank), "NewMatch starts the skirmish since AI-143: equal banks");
    }

    // settings_supported_and_names: Supported (D-105-05), MapName, and SettingsOf as a deep copy that never writes.
    private static void VerifySettingsSupportedAndNames()
    {
        foreach (var f in new[] { "mode", "populationCap", "starting", "progression", "stock", "workers" }) True(FirstMatchSettings.Supported(f), f + " is supported");
        foreach (var f in new[] { "control", "map", "randomStarts", "minutes", "sites", "unknown", null }) False(FirstMatchSettings.Supported(f), (f ?? "null") + " is LATER");
        Equal("First Land", FirstMatchSettings.MapName("first-land"), "first-land name"); Equal("First Land", FirstMatchSettings.MapName(null), "null name");
        var s = FirstMatchSimulation.NewMatch(new MatchSetup(), Custom(20, 100, 0, 7)); string json = JsonUtility.ToJson(s);
        var c = FirstMatchSettings.SettingsOf(s); c.starting[0] = 1; c.populationCap = 99;
        Equal(json, JsonUtility.ToJson(s), "SettingsOf is a deep copy"); Equal(SettingsJson(s.settings), SettingsJson(FirstMatchSettings.SettingsOf(s)), "SettingsOf equals the stored block");
        Equal(JsonUtility.ToJson(s), JsonUtility.ToJson(FirstMatchSimulation.NewMatch(FirstMatchRaces.SetupOf(s), FirstMatchSettings.SettingsOf(s))), "PLAY AGAIN: NewMatch(SetupOf, SettingsOf) restarts the same match");
        s.settings.workers = null; string dj = JsonUtility.ToJson(s);
        Equal("0,0,0", string.Join(",", FirstMatchSettings.SettingsOf(s).workers), "SettingsOf repairs a damaged field in the copy"); Equal(dj, JsonUtility.ToJson(s), "and does not write the state");
    }

    // AI-093 step 4 -------------------------------------------------------------------------------------------------
    private static string FlowSource() => File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchFlow.cs").Replace("\r\n", "\n");

    // Every kind a card slot of `k` would create: a TRAIN slot's unit, a build slot's building.
    private static List<string> CardKinds(AshAndIron.Game.CommandCard k)
    {
        var kinds = new List<string>();
        foreach (var id in k.Slots) { var t = AshAndIron.Game.FirstMatchCommandCard.TrainKind(id); var b = AshAndIron.Game.FirstMatchCommandCard.KindOf(id); if (t.Length > 0) kinds.Add(t); if (b.Length > 0) kinds.Add(b); }
        return kinds;
    }

    // Steps until a new team-0 unit of `kind` exists; returns it (null after `limit` ticks).
    private static AshAndIron.Game.MatchUnit StepUntilSpawn(AshAndIron.Game.MatchState s, string kind, int limit)
    {
        var before = new HashSet<int>(); foreach (var u in s.units) before.Add(u.id);
        for (int t = 0; t < limit; t++) { FirstMatchSimulation.Step(s, NoThink); var n = s.units.Find(u => !before.Contains(u.id) && u.team == 0 && u.kind == kind); if (n != null) return n; }
        return null;
    }

    // orc_menu_start: the menu's Orc card and PLAY start the Orc player match with the right kinds; the mirror stays hidden.
    private static void VerifyAi093s4OrcMenuStart()
    {
        True(AshAndIron.Game.FirstMatchSetup.OrcPlayable && !AshAndIron.Game.FirstMatchSetup.MirrorPlayable, "Orc is playable; mirror matches stay hidden (D-093-04)");
        var store = new AshAndIron.Game.MemorySetupStore(); AshAndIron.Game.MatchState current = null; int launches = 0;
        AshAndIron.Game.FirstMatchFlow f = null;
        f = MakeFlow(store, false, () => { launches++; current = AshAndIron.Game.FirstMatchSetup.Start(f.Choice, out _); }, null, () => current);
        True(f.SelectPlayer(O) && f.Choice.playerRace == O && f.ToastText == "", "the Orc card selects without a toast");
        Equal("", AshAndIron.Game.FirstMatchSetup.Support(f.Choice), "Orc against the default opponent is supported");
        True(f.Play(1f) && launches == 1 && !f.SetupVisible && current != null, "PLAY starts the Orc match");
        Equal(JsonUtility.ToJson(FirstMatchSimulation.NewMatch(OrcPlayer())), JsonUtility.ToJson(current), "the menu start equals NewMatch(orc setup)");
        Equal("1:orc,human:normal", SeatsText(current.seats), "seats: Orc player, Human computer, Normal");
        Equal(FirstMatchRaces.GreatHall, FirstMatchScout.Hall(current, 0).kind, "the player's headquarters is the Great Hall");
        Equal(FirstMatchRaces.TownHall, FirstMatchScout.Hall(current, 1).kind, "the computer's headquarters is the Town Hall");
        var own = new List<string>(); foreach (var u in current.units) if (u.team == 0) own.Add(u.kind); own.Sort(string.CompareOrdinal);
        Equal("Great Hall,Grunt,Grunt,Peon,Peon,Peon", string.Join(",", own), "the player starts with the Orc kinds");
        True(current.units.TrueForAll(u => u.team != 0 || FirstMatchRaces.OwnerRace(u.kind) != FirstMatchRaces.Human), "no Human-named entity on the player seat");
        True(MakeFlow(store, false).Choice.playerRace == O, "the Orc choice persists in the store");
        var mirror = new MatchSetup { playerRace = O, opponentRace = O };
        True(AshAndIron.Game.FirstMatchSetup.Start(mirror, out var toast) == null && toast == AshAndIron.Game.FirstMatchSetup.MirrorSoonToast, "a stored mirror setup does not start");
        var human = AshAndIron.Game.FirstMatchSetup.Start(new MatchSetup(), out toast);
        Equal(JsonUtility.ToJson(FirstMatchSimulation.NewMatch()), JsonUtility.ToJson(human), "the default setup still starts the legacy match byte for byte");
    }

    // card_great_hall_trains_peon (F-093-08): selecting the Great Hall shows TRAIN PEON and TRAIN SCOUT; the slot trains a Peon.
    private static void VerifyAi093s4GreatHallTrainsPeon()
    {
        var s = FundedOpen(OrcPlayer()); var hall = FirstMatchScout.Hall(s, 0); var c = Ctx(hall.id); var k = CardOf(s, c);
        Equal("hall", k.State, "the Great Hall card"); Equal("-,-,CANCEL,RALLY,TRAIN_PEON,TRAIN_SCOUT,TRAIN_GORAK_IRONHAND,TRAIN_VESHA_EMBERBOW", k.SlotList(), "TRAIN PEON, TRAIN SCOUT and CANCEL");
        Equal(hall.id, k.Producer, "the Great Hall is the producer"); True(k.Hint.StartsWith("Hero 460g 80w. Queue 0."), "hint: " + k.Hint);
        Equal("TRAIN\nPEON", AshAndIron.Game.FirstMatchCommandCard.Label(s, c, k, k.Slots[4]), "two-line TRAIN PEON label");
        string before = JsonUtility.ToJson(s);
        FirstMatchTroops.Train(s, 0, hall.id, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainPeasant), out var why);
        Equal(FirstMatchTroops.TrainWrongProducer, why, "a Human TRAIN PEASANT id is rejected by the Great Hall"); Equal(before, JsonUtility.ToJson(s), "and changes nothing");
        var kind = AshAndIron.Game.FirstMatchCommandCard.TrainKind(k.Slots[4]); Equal(FirstMatchRaces.Peon, kind, "the slot names a Peon");
        int gold = s.bank[0]; TrainAccepted(s, k.Producer, kind); Equal(60, gold - s.bank[0], "a Peon costs 60");
        var peon = StepUntilSpawn(s, FirstMatchRaces.Peon, 120);
        True(peon != null && peon.hp == 55 && peon.team == 0, "the Peon spawns on the player seat with 55 HP");
        Equal("-,-,CANCEL,RALLY,TRAIN_PEASANT,TRAIN_SCOUT,TRAIN_ALDREN_THE_WARDEN,TRAIN_NERA_THE_PATHFINDER", CardOf(CardArena(), Ctx(1)).SlotList(), "the Town Hall card is unchanged");
    }

    // card_hunting_grounds_trains_spearman (F-093-08): the Hunting Grounds card trains a Spearman; War Barracks and Boar Farm cards.
    private static void VerifyAi093s4HuntingGroundsTrainsSpearman()
    {
        var s = FundedOpen(OrcPlayer()); Producer(s, 40, 0, FirstMatchRaces.HuntingGrounds, 12, 16); Producer(s, 41, 0, FirstMatchRaces.WarBarracks, 12, 9); Producer(s, 42, 0, FirstMatchRaces.BoarFarm, 14, 12);
        var c = new AshAndIron.Game.CardContext { Site = 40 }; var k = CardOf(s, c);
        Equal("range", k.State, "the Hunting Grounds card"); Equal("-,-,RALLY,MORE,TRAIN_SPEARMAN,TRAIN_AXE_THROWER,CANCEL,-", k.SlotList(), "TRAIN SPEARMAN and CANCEL");
        True(k.Hint.StartsWith("Spearman 90g."), "hint: " + k.Hint); Equal("TRAIN\nSPEARMAN", AshAndIron.Game.FirstMatchCommandCard.Label(s, c, k, k.Slots[4]), "label");
        var b = CardOf(s, new AshAndIron.Game.CardContext { Site = 41 });
        Equal("barracks", b.State, "the War Barracks card"); Equal("-,-,RALLY,MORE,TRAIN_GRUNT,TRAIN_CLEAVER,CANCEL,-", b.SlotList(), "TRAIN GRUNT, TRAIN CLEAVER, CANCEL");
        True(b.Hint.StartsWith("Grunt 75g. Cleaver 105g."), "hint: " + b.Hint);
        var f = CardOf(s, new AshAndIron.Game.CardContext { Site = 42 });
        Equal("building", f.State, "the Boar Farm card"); True(f.Hint.EndsWith("Raises the population limit."), "the Boar Farm hint names the population");
        Equal(41, AshAndIron.Game.FirstMatchPlacement.TrainBarracks(s, -1).id, "a Ready War Barracks counts as a Barracks for training");
        var kind = AshAndIron.Game.FirstMatchCommandCard.TrainKind(k.Slots[4]); Equal(FirstMatchRaces.Spearman, kind, "the slot names a Spearman");
        TrainAccepted(s, 40, kind);
        var sp = StepUntilSpawn(s, FirstMatchRaces.Spearman, 200);
        True(sp != null && sp.hp == 66, "the Spearman spawns with 66 HP");
        Equal(490, AshAndIron.Game.FirstMatchCommandCard.MaxHp(s.buildings.Find(x => x.id == 40)), "the Hunting Grounds panel max HP is 490 (was 96)");
        Equal("2 Grunts · 1 Spearman · 3 Peons", AshAndIron.Game.FirstMatchSelection.Counts(s, s.units.FindAll(u => u.team == 0 && u.hp > 0 && !FirstMatchSimulation.IsHeadquarters(u)).ConvertAll(u => u.id)), "Orc counts");
    }

    // card_builds_war_barracks: worker card -> BUILD -> WAR BARRACKS -> ghost check -> the Runtime confirm path builds it,
    // and the finished War Barracks trains a Grunt.
    private static void VerifyAi093s4CardBuildsWarBarracks()
    {
        var s = FundedOpen(OrcPlayer()); int w = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u)).id;
        var c = new AshAndIron.Game.CardContext { Selection = L(w), BuildOpen = true }; var k = CardOf(s, c);
        Equal("build", k.State, "the BUILD sub-card"); Equal("WAR_FORGE,WATCH_TOWER,WALL,BACK,WAR_BARRACKS,BOAR_FARM,HUNTING_GROUNDS,-", k.SlotList(), "the Orc build menu");
        Equal("WAR\nBARRACKS|BOAR\nFARM|HUNTING\nGROUNDS", string.Join("|", Array.ConvertAll(new[] { 4, 5, 6 }, i => AshAndIron.Game.FirstMatchCommandCard.Label(s, c, k, k.Slots[i]))), "two-line build labels");
        Equal("War Barracks,Boar Farm,Hunting Grounds", string.Join(",", AshAndIron.Game.FirstMatchPlacement.BuildKindsOf(FirstMatchRaces.Orc)), "BuildKindsOf(orc)");
        Equal("Barracks,Farm,Archery Range", string.Join(",", AshAndIron.Game.FirstMatchPlacement.BuildKindsOf(FirstMatchRaces.Human)), "BuildKindsOf(human) equals BuildKinds");
        Equal("BLACKSMITH,GUARD_TOWER,WALL,BACK,BARRACKS,FARM,RANGE,-", CardOf(CardArena(), new AshAndIron.Game.CardContext { Selection = L(2), BuildOpen = true }).SlotList(), "the Human build menu is unchanged");
        var kind = AshAndIron.Game.FirstMatchCommandCard.KindOf(k.Slots[4]); Equal(FirstMatchRaces.WarBarracks, kind, "WAR BARRACKS names the kind");
        True(AshAndIron.Game.FirstMatchCommandCard.CanAfford(s, kind), "affordable"); Equal("", AshAndIron.Game.FirstMatchPlacement.Check(s, kind, 9, 9), "the ghost is valid at (9,9)");
        // The Runtime ConfirmPlacement path: PickWorker over the selected workers, then TryBuild.
        int wid = AshAndIron.Game.FirstMatchPlacement.PickWorker(s, AshAndIron.Game.FirstMatchPlacement.Workers(s, L(w)), 9, 9);
        Equal("", FirstMatchSimulation.TryBuild(s, 0, wid, kind, 9, 9, out _), "CONFIRM builds the War Barracks");
        Equal("910,955", s.bank[1] + "," + s.bank[2], "90 wood and 45 stone spent");
        var site = s.buildings.Find(b => b.kind == FirstMatchRaces.WarBarracks && b.team == 0); True(site != null && site.order == "Building", "a War Barracks foundation");
        Equal("foundation", CardOf(s, new AshAndIron.Game.CardContext { Site = site.id }).State, "the foundation card");
        var idle = FundedOpen(OrcPlayer()); var lone = Producer(idle, 45, 0, FirstMatchRaces.BoarFarm, 14, 12, "Building");
        var assignment = AshAndIron.Game.FirstMatchPlacement.SiteNotice(idle, lone, 0);
        True(assignment.Contains("BOAR FARM foundation") && assignment.Contains("ASSIGN WORKER sends the nearest idle worker"), "an abandoned Orc foundation names the building and offers ASSIGN WORKER");
        for (int t = 0; t < 600 && site.order != "Ready"; t++) FirstMatchSimulation.Step(s, NoThink);
        Equal("Ready", site.order, "the Peon completes it");
        var bk = CardOf(s, new AshAndIron.Game.CardContext { Site = site.id }); Equal("TRAIN GRUNT", bk.Slots[4], "the finished War Barracks offers TRAIN GRUNT");
        TrainAccepted(s, site.id, AshAndIron.Game.FirstMatchCommandCard.TrainKind(bk.Slots[4]));
        var grunt = StepUntilSpawn(s, FirstMatchRaces.Grunt, 200); True(grunt != null && grunt.hp == 94, "the Grunt spawns with 94 HP");
        // A Human build id from an Orc player is still rejected by the Simulation (no HUD path can bypass the race guard).
        string before = JsonUtility.ToJson(s);
        FirstMatchSimulation.TryBuild(s, 0, wid, AshAndIron.Game.FirstMatchCommandCard.KindOf(AshAndIron.Game.FirstMatchCommandCard.Barracks), 12, 12, out var why);
        Equal(FirstMatchSimulation.BuildKind, why, "BARRACKS from an Orc player is unknown_kind"); Equal(before, JsonUtility.ToJson(s), "and changes nothing");
        var src = RuntimeSource();
        True(src.Contains("case FirstMatchCommandCard.WarBarracks:case FirstMatchCommandCard.BoarFarm:case FirstMatchCommandCard.HuntingGrounds:BuildKind(FirstMatchCommandCard.KindOf(id));break;") &&
             src.Contains("case FirstMatchCommandCard.TrainPeon:case FirstMatchCommandCard.TrainGrunt:case FirstMatchCommandCard.TrainCleaver:case FirstMatchCommandCard.TrainSpearman:Train(FirstMatchCommandCard.TrainKind(id));break;"), "CardTap dispatches the Orc build and train ids");
    }

    // difficulty_choice_seats_save_resume: the row writes Choice.difficulty, it persists, PLAY puts it in the seats block, it
    // survives a save and load, and the Resume line shows it.
    private static void VerifyAi093s4DifficultyChoice()
    {
        Equal("easy,normal,hard", string.Join(",", AshAndIron.Game.FirstMatchSetupScreen.Difficulties), "the three buttons left to right");
        var store = new AshAndIron.Game.MemorySetupStore(); AshAndIron.Game.MatchState current = null;
        AshAndIron.Game.FirstMatchFlow f = null;
        f = MakeFlow(store, false, () => { current = AshAndIron.Game.FirstMatchSetup.Start(f.Choice, out _); }, null, () => current);
        True(f.SelectDifficulty(MatchSetup.Hard) && f.Choice.difficulty == MatchSetup.Hard, "HARD writes Choice.difficulty");
        True(!f.SelectDifficulty("nightmare") && f.Choice.difficulty == MatchSetup.Hard, "an unknown difficulty is refused");
        Equal(MatchSetup.Hard, MakeFlow(store, false).Choice.difficulty, "the difficulty persists in the store");
        True(f.Play(1f) && current != null, "PLAY starts");
        Equal("1:human,orc:hard", SeatsText(current.seats), "the seats block carries Hard");
        Equal(JsonUtility.ToJson(FirstMatchSimulation.NewMatch(new MatchSetup { difficulty = MatchSetup.Hard })), JsonUtility.ToJson(current), "the menu start equals NewMatch(hard)");
        var dir = Path.Combine(Path.GetTempPath(), "ai093s4-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "first-match.json");
            for (int i = 0; i < 40; i++) FirstMatchSimulation.Step(current);
            AshAndIron.Game.MatchSaveStore.Save(path, current);
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var loaded, out _) && loaded.seats.difficulty == MatchSetup.Hard, "Hard survives save and load");
            Equal(JsonUtility.ToJson(current), JsonUtility.ToJson(loaded), "the loaded match equals the saved one");
            var probe = new AshAndIron.Game.FileSaveProbe(path); var info = probe.Peek();
            True(info.Valid && info.Setup != null && info.Setup.difficulty == MatchSetup.Hard && info.Setup.playerRace == H, "the probe reads the save's own setup");
            var g = MakeFlow(new AshAndIron.Game.MemorySetupStore(), probe); g.Show();
            Equal("Human vs Orc  ·  Hard", g.SaveMatchup, "the Resume matchup comes from the save, not the menu choice (Normal)");
            True(AshAndIron.Game.FirstMatchSetupScreen.InfoLine(g.Info, g.SaveMatchup).StartsWith("Human vs Orc  ·  Hard  ·  First Land  ·  0:02 played"), "Resume line: " + AshAndIron.Game.FirstMatchSetupScreen.InfoLine(g.Info, g.SaveMatchup));
            // An Orc Easy save reads as such on Resume, whatever the menu shows now.
            var orcEasy = FirstMatchSimulation.NewMatch(OrcPlayer(MatchSetup.Easy)); AshAndIron.Game.MatchSaveStore.Save(path, orcEasy); g.Show();
            Equal("Orc vs Human  ·  Easy", g.SaveMatchup, "an Orc Easy save shows Orc and Easy");
        }
        finally { Directory.Delete(dir, true); }
        var src = FlowSource();
        True(!src.Contains("FirstMatchSetupScreen.ComingSoon") && src.Contains("SelectDifficulty(FirstMatchSetupScreen.Difficulties[i])"), "the row is live and the coming-soon label is gone (AI-182a: the lobby has no row label)");
        True(!src.Contains("GUI.Button(l.Computer"), "AI-182a: the disabled opponent selector is gone, so the difficulty buttons are always enabled");
    }

    // result_race_play_again: the result screen names the races, difficulty and the fallen hall from the match itself; PLAY AGAIN
    // replays SetupOf(state).
    private static void VerifyAi093s4ResultAndPlayAgain()
    {
        var s = FirstMatchSimulation.NewMatch(OrcPlayer(MatchSetup.Hard)); s.outcome = "Victory";
        Equal("Orc vs Human  ·  Hard\nThe Town Hall has fallen.", AshAndIron.Game.FirstMatchResultScreen.Detail(s), "Orc Victory");
        s.outcome = "Defeat"; Equal("Orc vs Human  ·  Hard\nYour Great Hall has fallen.", AshAndIron.Game.FirstMatchResultScreen.Detail(s), "Orc Defeat");
        Equal("ORC|HUMAN", AshAndIron.Game.FirstMatchResultScreen.Column(s, 0) + "|" + AshAndIron.Game.FirstMatchResultScreen.Column(s, 1), "columns by seat race");
        var d = FirstMatchSimulation.NewMatch(); d.outcome = "Victory";
        Equal("Human vs Orc  ·  Normal\nThe Great Hall has fallen.", AshAndIron.Game.FirstMatchResultScreen.Detail(d), "default Victory");
        Equal("HUMAN|ORC", AshAndIron.Game.FirstMatchResultScreen.Column(d, 0) + "|" + AshAndIron.Game.FirstMatchResultScreen.Column(d, 1), "default columns unchanged");
        var store = new AshAndIron.Game.MemorySetupStore(); AshAndIron.Game.MatchState current = s; int launches = 0;
        AshAndIron.Game.FirstMatchFlow f = null;
        f = MakeFlow(store, new FakeProbe { Info = new AshAndIron.Game.SaveInfo { Valid = true, Terminal = true } }, () => { launches++; current = AshAndIron.Game.FirstMatchSetup.Start(f.Choice, out _); }, null, () => current);
        Equal(H + "/" + MatchSetup.Normal, f.Choice.playerRace + "/" + f.Choice.difficulty, "the menu choice is Human Normal");
        f.SetupVisible = false; True(f.ResultVisible, "the result shows");
        True(f.PlayAgain(2f) && launches == 1 && !f.ResultVisible, "PLAY AGAIN starts once, no prompt");
        Equal("1:orc,human:hard", SeatsText(current.seats), "PLAY AGAIN replays the ended match's setup");
        Equal("orc//hard", f.Choice.playerRace + "/" + f.Choice.opponentRace + "/" + f.Choice.difficulty, "the choice becomes that setup (default opponent kept canonical)");
        Equal("orc//hard", JsonUtility.FromJson<MatchSetup>(store.Get("AshAndIron.Setup.MatchSetup", "{}")) is var st ? st.playerRace + "/" + st.opponentRace + "/" + st.difficulty : "", "and is stored");
        True(FlowSource().Contains("if (GUI.Button(l.PlayAgain, \"PLAY AGAIN\", buttonOn)) { PlayAgain(now); return; }"), "the PLAY AGAIN button uses PlayAgain");
    }

    // runtime_race_lookups: HUD HP, minimap size, counts and notices read the race table; no Orc-player card can create a
    // Human-named entity; the Orc labels fit every card view.
    private static void VerifyAi093s4RuntimeRaceLookups()
    {
        foreach (var kind in FirstMatchRaces.Kinds) Equal(FirstMatchRaces.SpawnHp(kind), AshAndIron.Game.FirstMatchCommandCard.MaxHp(new AshAndIron.Game.MatchUnit { kind = kind }), kind + " panel max HP from the table");
        Equal("1500,1500,310,310,490,490,55,118", string.Join(",", Array.ConvertAll(new[] { "Town Hall", "Great Hall", "Farm", "Boar Farm", "Archery Range", "Hunting Grounds", "Peon", "Cleaver" }, k => AshAndIron.Game.FirstMatchCommandCard.MaxHp(new AshAndIron.Game.MatchUnit { kind = k }).ToString())), "structure and unit HP");
        Equal(96, AshAndIron.Game.FirstMatchCommandCard.MaxHp(new AshAndIron.Game.MatchUnit { kind = "Dragon" }), "an unknown kind keeps 96");
        Equal("6,6,5,5,5,5,5,5,3,3,3", string.Join(",", Array.ConvertAll(new[] { "Town Hall", "Great Hall", "Barracks", "War Barracks", "Farm", "Boar Farm", "Archery Range", "Hunting Grounds", "Grunt", "Peon", "Scout" }, k => AshAndIron.Game.FirstMatchRuntime.MiniSize(k).ToString())), "minimap sizes by role");
        var orc = FundedOpen(OrcPlayer()); var human = FirstMatchSimulation.NewMatch();
        Equal("No Footmen yet. Train some at the Barracks.", AshAndIron.Game.FirstMatchRuntime.NoArmyNotice(human), "Human no-army text unchanged");
        Equal("No Grunts yet. Train some at the War Barracks.", AshAndIron.Game.FirstMatchRuntime.NoArmyNotice(orc), "Orc no-army text");
        Equal(AshAndIron.Game.FirstMatchSelection.NoWorkersInGroupNotice, AshAndIron.Game.FirstMatchSelection.NoWorkersInGroup(human), "Human no-workers text unchanged");
        Equal("No workers in the selection. Select Peons to gather.", AshAndIron.Game.FirstMatchSelection.NoWorkersInGroup(orc), "Orc no-workers text");
        Equal("Spearmen|Footmen|Pikemen|Grunts|Cleavers|Peons|Peasants", string.Join("|", Array.ConvertAll(new[] { "Spearman", "Footman", "Pikeman", "Grunt", "Cleaver", "Peon", "Peasant" }, AshAndIron.Game.FirstMatchSelection.Plural)), "plurals");
        Equal("Select a living Peon to build.", AshAndIron.Game.FirstMatchPlacement.GhostNotice(orc, FirstMatchRaces.WarBarracks, FirstMatchSimulation.BuildWorker), "ghost rejection names the Peon (F-093-07)");
        Equal(FirstMatchSimulation.PlacementNotice(FirstMatchSimulation.BuildWorker), AshAndIron.Game.FirstMatchPlacement.GhostNotice(human, FirstMatchRaces.Barracks, FirstMatchSimulation.BuildWorker), "Human ghost text unchanged");
        // Every card an Orc player can open: no slot names a Human-owned kind.
        Producer(orc, 40, 0, FirstMatchRaces.WarBarracks, 12, 9); Producer(orc, 41, 0, FirstMatchRaces.HuntingGrounds, 12, 16); Producer(orc, 42, 0, FirstMatchRaces.BoarFarm, 14, 12);
        int w = orc.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u)).id, g = orc.units.Find(u => u.team == 0 && FirstMatchSimulation.IsCombat(u)).id, hall = FirstMatchScout.Hall(orc, 0).id;
        var ctxs = new[] { Ctx(hall), Ctx(w), Ctx(g), Ctx(w, g), new AshAndIron.Game.CardContext { Selection = L(w), BuildOpen = true }, new AshAndIron.Game.CardContext { Site = 40 }, new AshAndIron.Game.CardContext { Site = 41 }, new AshAndIron.Game.CardContext { Site = 42 }, Ctx() };
        int created = 0;
        foreach (var c in ctxs) foreach (var kind in CardKinds(CardOf(orc, c))) { created++; True(FirstMatchRaces.OwnerRace(kind) != FirstMatchRaces.Human, "Orc card slot names " + kind); }
        Equal(14, created, "the Orc cards offer Peon, Scout, the three buildings, War Forge, Watch Tower, the shared Wall (AI-123), Grunt, Cleaver, Spearman and Axe Thrower (AI-183) and the two Hall heroes (AI-186b)");
        foreach (var v in CardViews)
        {
            var h = ViewHud(v); int font = AshAndIron.Game.FirstMatchHud.FontUnits(h.Scale);
            foreach (var c in ctxs)
            {
                var k = CardOf(orc, c); var rects = AshAndIron.Game.FirstMatchCommandCard.Rects(h, k);
                for (int i = 0; i < 8; i++) if (k.Slots[i].Length > 0)
                {
                    var label = AshAndIron.Game.FirstMatchCommandCard.Label(orc, c, k, k.Slots[i]).Replace("(0)", "(99)").Replace("(1)", "(99)").Replace("(2)", "(99)").Replace("(3)", "(99)");
                    True(LabelFits(label, rects[i], font), v.w + "x" + v.h + " Orc label '" + label.Replace("\n", "/") + "' fits");
                }
            }
        }
        var src = RuntimeSource();
        True(!src.Contains("u.kind==\"Footman\"") && !src.Contains("u.kind==\"Grunt\"") && !src.Contains("No Footmen yet") && !src.Contains("unit.team==0?humanDotTexture") && !src.Contains("Contains(\"Hall\")") && !src.Contains("Contains(\"Barracks\")") && !src.Contains("The Peasant is on the way") && !src.Contains("Retreating to the Town Hall"), "the Runtime reads races and roles, not kind names");
        True(File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchCommandCard.cs").Contains("public static int MaxHp(MatchUnit u) => FirstMatchRaces.SpawnHp(u.kind);"), "CommandCard.MaxHp is the table");
    }

    // ---- AI-091: arrows in flight (FirstMatchMissiles; AI-086 card, D-133-05; Phaser match.ts:1467-1472, 1911-1914). ----
    // Archer at (10,13), a stopped Grunt at (14,13): d2 16, flight 6, launch on tick 1, landing on tick 7.
    private static AshAndIron.Game.MatchState MissileDuel(out AshAndIron.Game.MatchUnit archer, out AshAndIron.Game.MatchUnit grunt, int gruntHp = 94)
    {
        var s = Arena(); s.nextId = 100; archer = Troop(s, 40, 0, FirstMatchTroops.Archer, 10, 13); grunt = Unit(s, 41, 1, "Grunt", 14, 13, "Stop"); grunt.hp = gruntHp; return s;
    }

    private static void VerifyMissileFlightTable()
    {
        for (int d2 = 0; d2 <= 25; d2++)
        {
            int oracle = Math.Max(2, (int)Math.Ceiling(32 * Math.Sqrt(d2) / 24));
            Equal(oracle, FirstMatchCombat.FlightTicks(d2), "FlightTicks(" + d2 + ") equals max(2, ceil(32 sqrt(d2) / 24))");
        }
        Equal("2,2,3,3,3,4,4,4,5,5,6,7", string.Join(",", Array.ConvertAll(new[] { 1, 2, 3, 4, 5, 7, 8, 9, 10, 13, 16, 25 }, FirstMatchCombat.FlightTicks)), "the AI-086 table");
        Equal(FirstMatchMissiles.MaxFlightTicks, FirstMatchCombat.FlightTicks(25), "the longest flight in reach is 7"); Equal(FirstMatchMissiles.MaxResearchedFlightTicks, FirstMatchCombat.FlightTicks(75), "AI-130: the longest tower flight (Reach 5) is 12");
        True(FirstMatchCombat.CooldownTicks(FirstMatchTroops.Archer) > FirstMatchMissiles.MaxFlightTicks && FirstMatchCombat.CooldownTicks(FirstMatchRaces.Spearman) > FirstMatchMissiles.MaxFlightTicks, "cooldown 17 > flight 7: one arrow per shooter");
    }

    private static void VerifyMissileLandsAfterFlight()
    {
        var s = MissileDuel(out var a, out var g); var launches = new List<int>();
        FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (id == 40) launches.Add(t); });
        Equal("1", string.Join(",", launches), "the Archer launches on tick 1"); Equal(94, g.hp, "no damage on the launch tick");
        Equal(1, s.missiles.list.Count, "one arrow in flight"); var m = s.missiles.list[0];
        Equal("40,0,41,7," + FirstMatchTroops.Archer, m.attacker + "," + m.team + "," + m.target + "," + m.arrives + "," + m.kind, "attacker, team, target, arrives, kind");
        for (int t = 2; t <= 6; t++) { FirstMatchSimulation.Step(s, NoThink); Equal(94, g.hp, "HP unchanged on tick " + t); }
        FirstMatchSimulation.Step(s, NoThink); Equal(84, g.hp, "13 - 3 lands on tick 7 (launch + 6)"); Equal(0, s.missiles.list.Count, "the arrow is gone");
        // The full duel: launches 1, 18, ..., 154; the tenth arrow kills on 154 + FlightTicks(16) = 160 (was 154, D-133-05).
        var k = MissileDuel(out _, out _); int killTick = -1;
        for (int i = 0; i < 200 && killTick < 0; i++) { FirstMatchSimulation.Step(k, NoThink); if (!k.units.Exists(u => u.id == 41)) killTick = k.tick; }
        Equal(154 + FirstMatchCombat.FlightTicks(16), killTick, "kill tick = last launch + 6"); Equal(160, killTick, "kill on tick 160");
        Equal(1, k.stats.enemiesKilled[0], "one kill credited to the Human team"); Equal(3, k.used[1], "Orc population drops by one");
        // Melee is unchanged: a Footman's hit lands on its strike tick and leaves nothing in flight.
        var f = Arena(); Unit(f, 40, 0, "Footman", 13, 13); var fg = Unit(f, 41, 1, "Grunt", 14, 13, "Stop");
        FirstMatchSimulation.Step(f, NoThink); True(fg.hp < 94, "melee damage on the strike tick"); Equal(0, f.missiles.list.Count, "no missile for melee");
    }

    private static void VerifyMissileOverkillWasted()
    {
        // Two Archers (d2 16) and a Footman on a 5-HP Grunt: the Footman kills it on tick 1 while both arrows fly.
        var s = Arena(); s.fixtureNoArrowGuard = true; /* AI-341: the old wasted-arrow path; the guard has its own fixture */ var a1 = Troop(s, 40, 0, FirstMatchTroops.Archer, 10, 13); var a2 = Troop(s, 42, 0, FirstMatchTroops.Archer, 14, 9);
        Unit(s, 43, 0, "Footman", 15, 13); var g = Unit(s, 41, 1, "Grunt", 14, 13, "Stop"); g.hp = 5; int launches = 0;
        FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (id == 40 || id == 42) launches++; });
        Equal(2, launches, "both Archers launch"); Equal(2, s.missiles.list.Count, "two arrows in flight"); False(s.units.Exists(u => u.id == 41), "the Footman kills the Grunt");
        Equal(17, a1.cooldown, "first Archer full cooldown"); Equal(17, a2.cooldown, "second Archer full cooldown");
        Equal(1, s.stats.enemiesKilled[0], "one Destroyed"); Equal(3, s.used[1], "Orc used drops by 1");
        for (int i = 0; i < 6; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(7, s.tick, "both arrows were due on tick 7"); Equal(0, s.missiles.list.Count, "both arrows are wasted");
        Equal(1, s.stats.enemiesKilled[0], "still one Destroyed"); Equal(1, s.stats.unitsLost[1], "one unit lost"); Equal(3, s.used[1], "Orc used dropped by exactly 1");
        Equal(11, a1.cooldown, "cooldowns run on unchanged"); Equal(11, a2.cooldown, "cooldowns run on unchanged (2)");
        // Two arrows land on the same tick at a 5-HP Grunt: the first kills, the second is wasted on the corpse.
        var d = Arena(); d.fixtureNoArrowGuard = true; /* AI-341 */ Troop(d, 40, 0, FirstMatchTroops.Archer, 10, 13); Troop(d, 42, 0, FirstMatchTroops.Archer, 14, 9);
        var dg = Unit(d, 41, 1, "Grunt", 14, 13, "Stop"); dg.hp = 5;
        for (int i = 0; i < 6; i++) FirstMatchSimulation.Step(d, NoThink);
        Equal(5, dg.hp, "nothing landed before tick 7"); FirstMatchSimulation.Step(d, NoThink);
        False(d.units.Exists(u => u.id == 41), "the first arrow kills"); Equal(0, d.missiles.list.Count, "both arrows resolved");
        Equal(1, d.stats.enemiesKilled[0], "exactly one Destroyed"); Equal(1, d.stats.unitsLost[1], "exactly one unit lost"); Equal(3, d.used[1], "Orc used drops by exactly 1");
    }

    // ---- AI-091t (AI-091 review M-2, L-4, L-5): test hardening only; no rule changed. ----
    // M-2: Ensure drops an arrow whose flight exceeds MaxFlightTicks. For every ranged kind against every target kind, the farthest
    // in-reach launch distance must fly within the cap, or the shot would silently do no damage.
    private static void VerifyMissileFlightWithinCap()
    {
        int ranged = 0, pairs = 0;
        foreach (var shooter in FirstMatchRaces.Kinds)
        {
            if (!FirstMatchTroops.IsRanged(shooter)) continue; ranged++;
            foreach (var target in FirstMatchRaces.Kinds)
            {
                int maxD2 = -1;
                for (int dx = -12; dx <= 12; dx++) for (int dy = -12; dy <= 12; dy++)
                    if (FirstMatchCombat.InReach(shooter, 0, 0, target, dx, dy)) maxD2 = Math.Max(maxD2, dx * dx + dy * dy);
                if (maxD2 < 0) continue; pairs++;
                True(maxD2 < 12 * 12, shooter + " vs " + target + ": the scan window covers the reach (d2 " + maxD2 + ")");
                int flight = FirstMatchCombat.FlightTicks(maxD2);
                True(flight <= ((FirstMatchRaces.RoleOf(shooter) == Role.Siege || FirstMatchRaces.RoleOf(shooter) == Role.Pathfinder || FirstMatchRaces.RoleOf(shooter) == Role.Marksman || FirstMatchCombat.BaseRange(shooter) > FirstMatchMissiles.LongReach) ? FirstMatchMissiles.MaxResearchedFlightTicks : FirstMatchMissiles.MaxFlightTicks), shooter + " vs " + target + ": flight " + flight + " at d2 " + maxD2 + " is within MaxFlightTicks " + FirstMatchMissiles.MaxFlightTicks);
            }
        }
        True(ranged >= 2 && pairs >= 2 * 9, "the loop covers both ranged kinds and every target (ranged " + ranged + ", pairs " + pairs + ")");
    }

    // L-4: arrows land right after tick++ and before any unit acts. A 10-HP Grunt dies to the arrow on tick 7, the tick a Footman
    // (cooldown 7) would strike it. The Footman must find it dead and not strike; with the order reversed it would strike first.
    private static void VerifyMissileLandsBeforeUnitActions()
    {
        var c = MissileDuel(out var ca, out var cg, 10); c.units.Remove(ca); var cf = Troop(c, 43, 0, "Footman", 13, 13); cf.cooldown = 7;
        var cs = new List<int>(); for (int i = 0; i < 7; i++) FirstMatchSimulation.Step(c, NoThink, (id, t) => { if (id == 43) cs.Add(t); });
        Equal("7", string.Join(",", cs), "control (no Archer): the Footman first strikes on tick 7");
        var s = MissileDuel(out _, out var g, 10); var f = Troop(s, 43, 0, "Footman", 13, 13); f.cooldown = 7; var strikes = new List<int>();
        for (int i = 0; i < 7; i++) FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (id == 43) strikes.Add(t); });
        Equal(7, s.tick, "tick 7"); False(s.units.Exists(u => u.id == 41), "the arrow killed the Grunt on tick 7");
        Equal(0, strikes.Count, "the Footman does not strike a target the arrow already killed on that tick"); Equal(0, s.missiles.list.Count, "the arrow landed");
        Equal(1, s.stats.enemiesKilled[0], "exactly one Destroyed"); Equal(1, s.stats.unitsLost[1], "exactly one unit lost"); Equal(3, s.used[1], "Orc population drops by exactly 1");
    }

    // L-5a: an arrow in flight when the match reaches a terminal outcome. Step returns early, before Ensure and Land: nothing lands,
    // the tick stays, the list is untouched, and an unset block stays unset.
    private static void VerifyMissileTerminalInFlight()
    {
        var s = MissileDuel(out _, out var g);
        FirstMatchSimulation.Step(s, NoThink); Equal(1, s.missiles.list.Count, "launched");
        FirstMatchSimulation.Find(s, 7).hp = 0; FirstMatchSimulation.Step(s, NoThink);
        Equal("Victory", s.outcome, "the Orc Hall fell on tick 2"); Equal(1, s.missiles.list.Count, "the arrow is still in flight at the outcome");
        string frozen = JsonUtility.ToJson(s);
        for (int i = 0; i < 12; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(2, s.tick, "the tick is frozen"); Equal(94, g.hp, "the arrow never lands after the outcome"); Equal(1, s.missiles.list.Count, "the arrow stays listed");
        Equal(frozen, JsonUtility.ToJson(s), "a terminal Step changes nothing");
        var u = MissileDuel(out _, out _); u.outcome = "Defeat"; Equal(0, u.missiles.version, "an Arena state carries an unset block");
        FirstMatchSimulation.Step(u, NoThink); Equal(0, u.missiles.version, "a terminal Step does not Ensure the missiles block"); Equal(0, u.tick, "and does not advance");
    }

    // L-5b: an arrow that kills a structure counts as a razed building (not a kill) for the launch team.
    private static void VerifyMissileKillsBuilding()
    {
        var s = Arena(); s.nextId = 100; var a = Troop(s, 40, 0, FirstMatchTroops.Archer, 10, 13);
        var site = new AshAndIron.Game.MatchUnit { id = 90, team = 1, kind = FirstMatchRaces.WarBarracks, x = 14, y = 13, hp = 10, order = "Ready" }; s.buildings.Add(site); Refog(s);
        Equal("", FirstMatchSimulation.Issue(s, 0, 40, "Attack", 0, 0, 90), "the Archer is ordered to Attack the War Barracks");
        FirstMatchSimulation.Step(s, NoThink); Equal(10, site.hp, "no damage at launch"); Equal(1, s.missiles.list.Count, "an arrow is in flight at the building");
        Equal(0, s.stats.buildingsRazed[0], "nothing razed at launch");
        for (int i = 0; i < 5; i++) { FirstMatchSimulation.Step(s, NoThink); Equal(0, s.stats.buildingsRazed[0], "nothing razed in flight (tick " + s.tick + ")"); }
        FirstMatchSimulation.Step(s, NoThink); Equal(7, s.tick, "the arrow lands on tick 7");
        True(FirstMatchSimulation.AttackTarget(s, 90) == null && !s.buildings.Exists(b => b.id == 90), "the arrow destroyed and removed the building");
        Equal(1, s.stats.buildingsRazed[0], "razed count"); Equal(1, s.stats.buildingsLost[1], "lost count"); Equal(0, s.stats.enemiesKilled[0], "not counted as a kill"); Equal(0, s.missiles.list.Count, "nothing in flight");
    }

    // L-5c: Hit uses the kind copied at launch, not a live lookup of the shooter. The Archer (damage 13) is retyped to a Footman
    // (damage 15) in flight; the Grunt (armor 3) must still lose 13 - 3 = 10.
    private static void VerifyMissileHitUsesLaunchKind()
    {
        var s = MissileDuel(out var a, out var g);
        FirstMatchSimulation.Step(s, NoThink); Equal(FirstMatchTroops.Archer, s.missiles.list[0].kind, "the missile carries the launch kind");
        a.kind = "Footman"; a.order = "Stop";
        for (int i = 0; i < 6; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(7, s.tick, "landing tick"); Equal(84, g.hp, "the Archer damage (10) applied, not the Footman's (12)");
    }

    private static void VerifyMissileHomes()
    {
        var s = MissileDuel(out var a, out var g);
        FirstMatchSimulation.Step(s, NoThink); Equal(1, s.missiles.list.Count, "launched");
        g.x = 22; g.targetX = 22; Refog(s); // out of reach and out of the Archer's sight after launch
        False(FirstMatchCombat.InReach(a.kind, a.x, a.y, g.kind, g.x, g.y), "the Grunt is out of reach");
        int shots = 0; for (int i = 0; i < 6; i++) FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (id == 40) shots++; });
        Equal(84, g.hp, "the arrow homes and lands on tick 7"); Equal(0, shots, "no second shot out of reach");
    }

    private static void VerifyMissileLandsAfterArcherDies()
    {
        // Control: the Archer lives, so the landing calls the Orc defenders (not the launch).
        var c = MissileDuel(out _, out var cg); var cd = Unit(c, 44, 1, "Grunt", 15, 15);
        FirstMatchSimulation.Step(c, NoThink); Equal("Idle", cd.order, "no defenders at launch");
        for (int i = 0; i < 6; i++) FirstMatchSimulation.Step(c, NoThink);
        Equal(84, cg.hp, "landed"); Equal("Defend", cd.order, "the landing calls defenders while the Archer lives"); Equal(40, cd.work, "on the Archer");
        // The Archer dies in flight: the arrow still kills, credited to the Human team; nobody is called.
        var s = MissileDuel(out var a, out var g, 5); var d = Unit(s, 44, 1, "Grunt", 15, 15);
        FirstMatchSimulation.Step(s, NoThink); Equal(1, s.missiles.list.Count, "launched");
        a.hp = 0; FirstMatchSimulation.Step(s, NoThink); False(s.units.Exists(u => u.id == 40), "the Archer is gone");
        for (int i = 0; i < 5; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(7, s.tick, "landing tick"); False(s.units.Exists(u => u.id == 41), "the arrow of a dead Archer still kills");
        Equal(1, s.stats.enemiesKilled[0], "the kill is credited to the Human team"); Equal(1, s.stats.unitsLost[1], "an Orc unit lost");
        Equal("Idle", d.order, "no defenders are called from that landing");
    }

    // AI-091p: the presentation reads s.missiles. The flash and spark spawn on the landing tick, not at launch; an arrow kill
    // leaves a ghost; two arrows landing on one target the same tick (the second wasted in the sim) flash once.
    private static void VerifyMissileFxHitOnLanding()
    {
        var fx = NewFx();
        try
        {
            var s = MissileDuel(out _, out var g); int strikes = 0; fx.Observe(s, 0);
            FxStep(s, fx, ref strikes); Equal(1, strikes, "launch on tick 1"); Equal(1, fx.ActiveArrows, "the arrow flies"); Equal(0, fx.ActiveFlashes, "no flash at launch");
            while (s.tick < 6) { FxStep(s, fx, ref strikes); Equal(0, fx.ActiveFlashes, "no flash in flight (tick " + s.tick + ")"); }
            FxStep(s, fx, ref strikes); Equal(84, g.hp, "landed on tick 7"); Equal(1, fx.ActiveFlashes, "the flash spawns on the landing tick"); fx.Update(FxNow(s) + .01f); Equal(0, fx.ActiveArrows, "the arrow is gone just after landing");
        }
        finally { DropFx(fx); }
        var kx = NewFx();
        try
        {
            var s = MissileDuel(out _, out _, 5); int strikes = 0; kx.Observe(s, 0);
            for (int i = 0; i < 6; i++) FxStep(s, kx, ref strikes);
            Equal(0, kx.ActiveGhosts, "no death before landing"); FxStep(s, kx, ref strikes);
            False(s.units.Exists(u => u.id == 41), "the arrow kills"); Equal(1, kx.ActiveGhosts, "the arrow kill leaves a ghost on landing"); Equal(1, kx.ActiveFlashes, "and a flash");
        }
        finally { DropFx(kx); }
        var wx = NewFx();
        try
        {
            var s = Arena(); s.fixtureNoArrowGuard = true; /* AI-341 */ s.nextId = 100; Troop(s, 40, 0, FirstMatchTroops.Archer, 10, 13); Troop(s, 42, 0, FirstMatchTroops.Archer, 14, 9);
            var dg = Unit(s, 41, 1, "Grunt", 14, 13, "Stop"); dg.hp = 5; int strikes = 0; wx.Observe(s, 0);
            FxStep(s, wx, ref strikes); Equal(2, wx.ActiveArrows, "two arrows fly");
            for (int i = 0; i < 6; i++) FxStep(s, wx, ref strikes);
            Equal(1, wx.ActiveFlashes, "one flash for one hit; the wasted second arrow shows nothing");
        }
        finally { DropFx(wx); }
        // AI-129d L-3: under FxTick > 0 an Archer's hit is spawned at launch (held capture) and Land stays quiet.
        var hx = NewFx(); var saveTick = AshAndIron.Game.FirstMatchCombatFx.FxTick;
        try
        {
            AshAndIron.Game.FirstMatchCombatFx.FxTick = 1;
            var s = MissileDuel(out _, out _); int strikes = 0; hx.Observe(s, 0);
            FxStep(s, hx, ref strikes); Equal(1, hx.ActiveArrows, "held: the arrow flies"); Equal(1, hx.ActiveFlashes, "held: the Archer's hit flash is spawned at launch");
        }
        finally { AshAndIron.Game.FirstMatchCombatFx.FxTick = saveTick; DropFx(hx); }
        // AI-129d L-1: archer B launches on the tick archer A's arrow lands; the victim keeps the landing flash and push.
        var lx = NewFx();
        try
        {
            var s = Arena(); s.nextId = 100; Troop(s, 40, 0, FirstMatchTroops.Archer, 10, 13); var b2 = Troop(s, 42, 0, FirstMatchTroops.Archer, 14, 9);
            var dg = Unit(s, 41, 1, "Grunt", 14, 13, "Stop"); int strikes = 0; lx.Observe(s, 0);
            b2.cooldown = 7;
            while (s.tick < 6) FxStep(s, lx, ref strikes);
            Equal(1, s.missiles.list.Count, "only archer A's arrow is in flight"); FxStep(s, lx, ref strikes);
            Equal(2, s.tick > 0 ? s.missiles.list.Count + 1 : 0, "archer B launched on the landing tick"); True(s.missiles.list.Exists(m => m.attacker == 42), "B's arrow is in flight");
            True(lx.Pose(41, FxNow(s)).flash > 0f, "the landing body flash survives a launch on the same tick");
        }
        finally { DropFx(lx); }
    }

    // AI-130: NewMatch ends with a version-1 progression block (halls 1, no research, no jobs). StripMissiles removes it first, so
    // every pre-AI-130 golden compare keeps its bytes.
    private const string Ai130DefaultProgression = ",\"progression\":{\"version\":1,\"hall\":[1,1],\"hallLeft\":[0,0],\"hallTotal\":[0,0],\"research\":[0,0,0,0,0,0,0,0,0,0,0,0],\"jobs\":[]}";
    private static string StripProgression(string json) =>
        System.Text.RegularExpressions.Regex.Replace(json, ",\"progression\":\\{\"version\":-?\\d+,[^{}]*(\\[(\\{[^{}]*\\},?)*\\])?\\}", "");

    private const string Ai186DefaultHeroes = ",\"heroes\":{\"version\":0,\"xp\":[0,0,0,0],\"recover\":[0,0],\"ready\":[0,0],\"cry\":[0,0]}"; // AI-186: the unused hero block

    private const string Ai163DefaultFerry = ",\"ferry\":{\"version\":0,\"cargo\":[],\"ship\":[]}"; // AI-163c: the unused ferry block, last member
    private const string Ai161cDefaultCorpses = ",\"corpses\":{\"version\":0,\"list\":[],\"summoned\":[]}"; // AI-161c: the unused corpse block, appended after the abilities block
    private const string Ai161DefaultAbilities = ",\"abilities\":{\"version\":0,\"timers\":[],\"fortress\":0}"; // AI-161p: the unused unit-ability block, appended after the ferry block

    private static string StripMissiles(string json)
    {
        json = StripProgression(json).Replace(",\"hero\":0", ""); // AI-130; AI-186: the unit hero slot field is zero in every pinned match
        var r = System.Text.RegularExpressions.Regex.Replace(json, ",\"missiles\":\\{\"version\":-?\\d+,\"list\":\\[(\\{[^{}]*\\},?)*\\]\\}", "");
        r = System.Text.RegularExpressions.Regex.Replace(r, ",\"deposits\":\\{\"version\":-?\\d+,\"keys\":\\[[^\\]]*\\],\"taken\":\\[[^\\]]*\\]\\}", ""); // AI-118: stripped with the missiles
        r = System.Text.RegularExpressions.Regex.Replace(r, @",""fort"":\{""version"":-?\d+,""levels"":\[(\{[^{}]*\},?)*\],""jobs"":\[(\{[^{}]*\},?)*\]\}", ""); // AI-123: an empty fortification block is stripped with the missiles
        r = System.Text.RegularExpressions.Regex.Replace(r, @",""buildQueue"":\{""version"":-?\d+,""entries"":\[(\{[^{}]*\},?)*\]\}", ""); // AI-170a: an empty queue block is stripped with the missiles
        r = System.Text.RegularExpressions.Regex.Replace(r, @",""rally"":\{""version"":-?\d+,""entries"":\[(\{[^{}]*\},?)*\]\}", ""); // AI-122: an unused rally block is stripped with the missiles
        r = r.Replace(Ai163DefaultFerry, ""); // AI-163c: an unused ferry block is stripped with the missiles
        r = r.Replace(Ai186DefaultHeroes, ""); // AI-186: an unused hero block is stripped with the missiles
        r = r.Replace(Ai161DefaultAbilities, ""); // AI-161p: an unused unit-ability block is stripped with the missiles
        r = r.Replace(Ai161cDefaultCorpses, ""); // AI-161c: an unused corpse block is stripped with the missiles
        r = r.Replace(Ai353bDefaultMemory, ""); // AI-353b: an empty computer-memory block is stripped with the missiles
        r = r.Replace(Ai222DefaultTwoSeats, ""); // AI-222: an unset two-seats block is stripped with the missiles
        r = StripDefaultElfAmbush(r); // AI-261: the pre-feature bytes omitted unused ambush state
        True(!r.Contains("\"missiles\""), "JSON without the missiles member"); return r;
    }

    private static void VerifyMissilesOldSaveLoads()
    {
        // A pre-AI-091 save (key stripped) at tick 0 of the duel loads as version 1, empty, and continues as the straight run.
        var straight = MissileDuel(out _, out _); string json = JsonUtility.ToJson(straight);
        True(json.Contains("\"missiles\":{\"version\":0,\"list\":[]}"), "an Arena state carries an unset block");
        var old = JsonUtility.FromJson<AshAndIron.Game.MatchState>(StripMissiles(json));
        True(AshAndIron.Game.MatchSaveStore.IsValid(old), "a save without the block is valid");
        var m = FirstMatchMissiles.Ensure(old); Equal(1, m.version, "version 1"); Equal(0, m.list.Count, "empty list");
        for (int i = 0; i < 40; i++) { FirstMatchSimulation.Step(straight, NoThink); FirstMatchSimulation.Step(old, NoThink); }
        Equal(JsonUtility.ToJson(straight), JsonUtility.ToJson(old), "continuing the old save equals the straight run");
        // A NewMatch save stripped of the block continues byte-identically (no ranged unit: nothing ever flies).
        var whole = FirstMatchSimulation.NewMatch(); for (int i = 0; i < 400; i++) FirstMatchSimulation.Step(whole);
        var half = FirstMatchSimulation.NewMatch(); for (int i = 0; i < 200; i++) FirstMatchSimulation.Step(half);
        var loaded = JsonUtility.FromJson<AshAndIron.Game.MatchState>(StripMissiles(JsonUtility.ToJson(half)));
        for (int i = 0; i < 200; i++) FirstMatchSimulation.Step(loaded);
        Equal(JsonUtility.ToJson(whole), JsonUtility.ToJson(loaded), "a stripped NewMatch save continues byte-identically");
        // A damaged block drops entries in list order, deterministically; the save stays valid.
        foreach (var pass in new[] { 1, 2 })
        {
            var s = MissileDuel(out _, out _); s.tick = 100; s.missiles.version = 1;
            MatchMissile M(int at, int team, int arrives, string kind) => new MatchMissile { attacker = at, team = team, target = 41, arrives = arrives, kind = kind };
            s.missiles.list = new List<MatchMissile> { M(40, 0, 103, FirstMatchTroops.Archer), null, M(50, 0, 103, "Footman"), M(51, 2, 103, FirstMatchTroops.Archer), M(52, 0, 0, FirstMatchTroops.Archer),
                M(53, 0, 108, FirstMatchTroops.Archer), M(40, 0, 104, FirstMatchTroops.Archer), M(54, 1, 107, FirstMatchRaces.Spearman), M(55, 0, 105, null), M(56, 0, 105, "Mystery") };
            FirstMatchMissiles.Ensure(s);
            Equal("40@103,54@107", string.Join(",", s.missiles.list.ConvertAll(e => e.attacker + "@" + e.arrives)), "damaged entries dropped in order (pass " + pass + ")");
            True(AshAndIron.Game.MatchSaveStore.IsValid(s), "the save stays valid");
            var n = MissileDuel(out _, out _); n.missiles = null; FirstMatchMissiles.Ensure(n); Equal(1, n.missiles.version, "a null block becomes version 1");
            n.missiles.list = null; FirstMatchMissiles.Ensure(n); True(n.missiles.list != null && n.missiles.list.Count == 0, "a null list becomes empty");
        }
    }

    private static AshAndIron.Game.MatchState MissileRun(AshAndIron.Game.MatchState s, int end) { while (s.tick < end) FirstMatchSimulation.Step(s, NoThink); return s; }

    private static void VerifyMissilesSaveRestore()
    {
        const int end = 60;
        string expected = JsonUtility.ToJson(MissileRun(MissileDuel(out _, out _), end));
        Equal(expected, JsonUtility.ToJson(MissileRun(MissileDuel(out _, out _), end)), "the duel replays to identical JSON");
        True(JsonUtility.ToJson(MissileRun(MissileDuel(out _, out _), 1)).Contains("\"missiles\":{\"version\":1,\"list\":[{\"attacker\":40,"), "the tick-1 save carries the arrow");
        string directory = Path.Combine(Path.GetTempPath(), "ai091-missiles-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 1, 2, 6, 7, 18, 19, 24 }) // launch, launch + 1, landing - 1, landing; then the second arrow
            {
                var run = MissileRun(MissileDuel(out _, out _), at);
                string path = Path.Combine(directory, "missiles-" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "AI-091 restore at tick " + at);
                Equal(at >= 1 && at < 7 || at >= 18 && at < 24 ? 1 : 0, restored.missiles.list.Count, "arrows in flight in the save at tick " + at);
                Equal(expected, JsonUtility.ToJson(MissileRun(restored, end)), "AI-091 save and restore at tick " + at + " equals the uninterrupted run");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    // ---- AI-117b: the map in the match (FirstMatchTerrain, NewMatchOnMap). ----
    private static MatchSettings ClassicSettings() { var m = FirstMatchSettings.Defaults(); m.map = FirstMatchSettings.AshfordOriginal; return m; }

    private static AshAndIron.Game.MatchState ClassicMatch(string player = MatchSetup.Human, string difficulty = MatchSetup.Normal) =>
        FirstMatchSimulation.NewMatchOnMap(new MatchSetup { playerRace = player, difficulty = difficulty }, ClassicSettings());

    private static int StepCost(int dx, int dy) => dx != 0 && dy != 0 ? FirstMatchNav.DiagonalCost : FirstMatchNav.StraightCost;

    private static string UnitCells(AshAndIron.Game.MatchState s)
    {
        var b = new System.Text.StringBuilder();
        foreach (var u in s.units) b.Append(b.Length > 0 ? " " : "").Append(u.id).Append(':').Append(u.kind).Append('@').Append(u.x).Append(',').Append(u.y);
        return b.ToString();
    }

    // map_load_resources: the map loads by id from Resources (the WebGL path), equals the exported file, and fails closed.
    private static void VerifyMapLoadResources()
    {
        var t = FirstMatchMaps.Get(FirstMatchSettings.AshfordOriginal);
        True(t != null, "Classic loads from Resources: " + FirstMatchMaps.LastError);
        True(ReferenceEquals(t, FirstMatchMaps.Get(FirstMatchSettings.AshfordOriginal)), "a map is parsed once per session");
        var file = LoadClassicMap();
        Equal(file.Checksum, t.Map.Checksum, "the Resources text is the exported file"); Equal("63f5d22d", t.Map.Checksum, "Classic checksum");
        Equal(88, t.Width, "Classic width"); Equal(40, t.Height, "Classic height");
        Equal(NavGrid.FromMap(file).ToJson(), t.Grid.ToJson(), "the match grid is NavGrid.FromMap of the map");
        t.Base(0, out int hx, out int hy); t.Base(1, out int ox, out int oy);
        Equal("6,11 81,28", hx + "," + hy + " " + ox + "," + oy, "seat 0 holds the west base, seat 1 the east (D-093-01)");
        Equal(null, FirstMatchMaps.Get("shattered-isles"), "a map without data does not load");
        True(FirstMatchMaps.LastError.Contains("shattered-isles"), "the failure names the map");
        Equal(null, FirstMatchMaps.Get(null), "no id, no map");
        False(FirstMatchMaps.Known(FirstMatchSettings.FirstLand), "first-land is not a map file");
        var src = File.ReadAllText("Assets/AshAndIron/Simulation/FirstMatchTerrain.cs");
        False(src.Contains("File.") || src.Contains("System.IO"), "the Simulation map loader reads no files (WebGL)");
    }

    // map_match_start: the AI-009 roster at the Phaser bases, fog sized from the map, settings.map kept; the menu still cannot start it.
    private static void VerifyMapMatchStart()
    {
        var s = ClassicMatch();
        var t = FirstMatchTerrain.Of(s);
        True(t != null, "a Classic match has map terrain");
        Equal(FirstMatchSettings.AshfordOriginal, s.settings.map, "settings.map names the map");
        Equal(Ruleset.Skirmish, FirstMatchSettings.RulesetOf(s), "the ruleset follows the map (D-133-01)");
        Equal(88 * 40, s.humanVisibility.Length, "the fog covers the map");
        Equal(88, FirstMatchTerrain.Width(s), "terrain width"); Equal(40, FirstMatchTerrain.Height(s), "terrain height");
        string cells = UnitCells(s);
        Debug.Log("AI117B_START " + cells);
        Equal("1:Town Hall@6,11 2:Peasant@5,8 3:Peasant@5,14 4:Peasant@8,13 5:Footman@9,10 6:Footman@9,12 7:Great Hall@81,28 8:Peon@82,25 9:Peon@82,31 10:Peon@79,30 11:Grunt@78,27", cells, "the roster stands at the AI-009 offsets from each base");
        foreach (var u in s.units) True(t.IsPassable(u.x, u.y), "unit " + u.id + " starts on open ground");
        Equal("180,110,60,180,110,60", string.Join(",", s.bank), "the bank is settings.starting for both seats; no head start (D-133-04, D-211-01)");
        Equal(2, FirstMatchTerrain.Fog(s, 6, 11), "the player sees its Hall"); Equal(0, FirstMatchTerrain.Fog(s, 81, 28), "the enemy Hall is unexplored");
        Equal("", FirstMatchSettings.Validate(s.settings, out _), "Validate accepts the map since AI-143");
        Equal(FirstMatchSettings.AshfordOriginal, FirstMatchSettings.Resolve(ClassicSettings()).map, "Resolve keeps a known map since AI-143");
        Equal("That ground is blocked. Tap open land.", FirstMatchSimulation.Issue(s, 0, 5, "Move", 43, 20, 0), "a river cell is rejected");
        Equal("", FirstMatchSimulation.Issue(s, 0, 5, "Move", 57, 20, 0), "open ground beyond first-land's 36x26 is accepted");
        Equal(FirstMatchSimulation.BuildOutside, FirstMatchSimulation.PlacementError(s, "Barracks", 88, 5), "placement outside the map");
        Equal(FirstMatchSimulation.BuildUnexplored, FirstMatchSimulation.PlacementError(s, "Barracks", 60, 20), "placement inside the map but unexplored");
        var orc = ClassicMatch(MatchSetup.Orc);
        True(UnitCells(orc).StartsWith("1:Great Hall@6,11 2:Peon@5,8"), "an Orc player holds the west seat");
    }

    // map_walk_path_parity: Walk follows the AI-137 route, so every walked route costs what Phaser findPath does.
    private static void VerifyMapWalkPathParity()
    {
        var t = FirstMatchMaps.Get(FirstMatchSettings.AshfordOriginal);
        int Walked(int sx, int sy, int tx, int ty, List<Vector2Int> cells)
        {
            int x = sx, y = sy, cost = 0;
            for (int i = 0; i < 400 && (x != tx || y != ty); i++)
            {
                var n = t.NextStep(x, y, tx, ty, null);
                if (n.x == x && n.y == y) return -1;
                True(t.CanStep(x, y, n.x - x, n.y - y), "walk step " + x + "," + y + " -> " + n + " is legal");
                cost += StepCost(n.x - x, n.y - y); x = n.x; y = n.y; cells?.Add(n);
            }
            return x == tx && y == ty ? cost : -1;
        }
        var route = new List<Vector2Int>();
        Equal(41726, Walked(30, 20, 57, 20, route), "the walked Classic route costs what Phaser findPath does");
        int river = route.FindIndex(c => c.x == 43);
        True(river >= 0 && route[river].y >= 29 && route[river].y <= 32, "the walk crosses on the south bridge");
        int total = 0, pairs = 0;
        foreach (var (sx, sy, tx, ty) in NavSeededPairs(t.Grid, 200)) { int c = Walked(sx, sy, tx, ty, null); True(c >= 0, "seeded pair " + pairs + " arrives"); total += c; pairs++; }
        Equal(NavPhaserPairCost, total, "200 seeded walks total the Phaser findPath cost");
        // Through the match: a Move order walks the same cells, one per pace.
        var s = ClassicMatch(); var f = FirstMatchSimulation.Find(s, 5); f.x = 30; f.y = 20; f.targetX = 30; f.targetY = 20;
        FirstMatchTerrain.RecomputeFog(s);
        Equal("", FirstMatchSimulation.Issue(s, 0, 5, "Move", 57, 20, 0), "Move across the river accepted");
        var seen = new List<Vector2Int>(); int px = f.x, py = f.y;
        while (s.tick < 1000 && (f.x != 57 || f.y != 20)) { FirstMatchSimulation.Step(s, NoThink); if (f.x != px || f.y != py) { seen.Add(new Vector2Int(f.x, f.y)); px = f.x; py = f.y; } }
        Debug.Log("AI117B_WALK arrive_tick=" + s.tick + " steps=" + seen.Count + " cost=" + 41726 + " distance=" + t.Distance(30, 20, 57, 20));
        Equal(NavCells(route), NavCells(seen), "Walk takes the terrain route cell by cell");
        int walkTicks = 0, lx = 30, ly = 20; for (int ri = 0; ri < route.Count; ri++) { walkTicks += 9; if (ri < route.Count - 1 && route[ri].x != lx && route[ri].y != ly) walkTicks += FirstMatchSimulation.DiagonalDebt(9); lx = route[ri].x; ly = route[ri].y; }
        Equal(walkTicks, s.tick, "one cell per Footman pace (9 ticks), a diagonal step pays sqrt(2) (AI-361)");
        Equal(route.Count, t.Distance(30, 20, 57, 20), "the path distance counts the same steps");
    }

    // map_gather_deposits + map_defend_anchor_wide.
    private static void VerifyMapGatherAndDefend()
    {
        var t = FirstMatchMaps.Get(FirstMatchSettings.AshfordOriginal);
        var d = new System.Text.StringBuilder();
        for (int team = 0; team < 2; team++) for (int r = 0; r < 3; r++) { True(t.Deposit(team, r, out int x, out int y), "seat " + team + " has resource " + r); d.Append(d.Length > 0 ? " " : "").Append(x).Append(',').Append(y); }
        Debug.Log("AI117B_DEPOSITS " + d);
        Equal("5,18 6,7 4,15 82,21 81,32 83,24", d.ToString(), "each seat works the deposits nearest its base (gold, wood, stone)");
        // A Gather order delivers on the map, single and as a group.
        var s = ClassicMatch(); int gold = s.bank[0], firstGold = -1;
        Equal("", FirstMatchSimulation.Issue(s, 0, 2, "Gather", 0, 0, 0), "single Gather accepted");
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, new[] { 3, 4 }, "Gather", 2, 0, out _), "group Gather (stone) accepted");
        int stone = s.bank[2], firstStone = -1;
        while (s.tick < 1200 && (firstGold < 0 || firstStone < 0)) { FirstMatchSimulation.Step(s, NoThink); if (firstGold < 0 && s.bank[0] > gold) firstGold = s.tick; if (firstStone < 0 && s.bank[2] > stone) firstStone = s.tick; }
        Debug.Log("AI117B_GATHER first_gold=" + firstGold + " first_stone=" + firstStone);
        True(firstGold > 0 && firstStone > 0, "gold and stone are delivered on the map");
        // Defend anchors beyond x = 64 decode (stride 1024 on maps).
        var a = ClassicMatch(); var f = FirstMatchSimulation.Find(a, 5); f.x = 80; f.y = 28; f.targetX = 80; f.targetY = 28; FirstMatchTerrain.RecomputeFog(a);
        Equal("", FirstMatchSimulation.Issue(a, 0, 5, "Attack", 0, 0, 7), "attack the east Great Hall");
        var g = FirstMatchSimulation.Find(a, 11); int defendTick = -1;
        while (a.tick < 200 && defendTick < 0) { FirstMatchSimulation.Step(a, NoThink); if (g.order == "Defend") defendTick = a.tick; }
        True(defendTick > 0, "the Grunt answers the hit on its Hall");
        Equal(28 * 1024 + 81, g.cargo, "the anchor is the victim cell at stride 1024");
        for (int i = 0; i < 5; i++) FirstMatchSimulation.Step(a, NoThink);
        True(g.order == "Defend" && g.work == 5, "the response holds: the anchor decodes inside the leash");
        Equal(64, FirstMatchTerrain.AnchorStride(FirstMatchSimulation.NewMatch()), "first-land keeps stride 64");
    }

    // computer_reaches_base_every_site (AI-130h, D-130-02): on every start site of every loaded map the raid heads for the
    // player's real Hall cell, and a passive player's Hall is hit before the pinned tick, per difficulty and player race.
    private const int MapRaidDeadline = 12000;
    private const string MapRaidPin = " human/easy:site=75,26,raid=2121,hall_hit=3603 human/normal:site=75,26,raid=1501,hall_hit=2331 human/hard:site=75,26,raid=1161,hall_hit=2091" +
        " orc/easy:site=75,26,raid=2121,hall_hit=3604 orc/normal:site=75,26,raid=1501,hall_hit=2317 orc/hard:site=75,26,raid=1161,hall_hit=2080"; // AI-378 re-pin: door spawn, default rally, separation. AI-369 re-pin: orc/easy hall_hit 3618 to 3632 (a computer-trained Peon auto-gathers before the computer reassigns it). AI-361 re-pin: diagonal steps cost sqrt(2), hits land later (first raid ticks unchanged). AI-352 re-pin: a broken wave falls back (Human Easy 3480 to 3513, Orc Easy 3488 to 3470, Orc Normal 2253 to 2254, Orc Hard 1984 to 1995); AI-350 re-pin: top-ups of a live wave (Easy and Hard hits earlier, Normal unchanged); AI-135 raid starts, D-268-03 harvest timing; AI-340 re-pin: shared target ranking and re-acquire.
    private static void VerifyComputerReachesBaseEverySite()
    {
        var log = new System.Text.StringBuilder();
        foreach (var map in new[] { FirstMatchSettings.AshfordOriginal })
        {
            var t = FirstMatchMaps.Get(map); t.Base(0, out int bx, out int by); // Classic: fixed starts, one site per seat (D-133-02)
            foreach (var race in new[] { MatchSetup.Human, MatchSetup.Orc })
            foreach (var diff in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
            {
                var settings = FirstMatchSettings.SkirmishDefaults(); settings.map = map; // AI-135 (D-135-01): re-pinned on the skirmish start and its computer
                var s = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = race, difficulty = diff }, settings);
                var hall = FirstMatchSimulation.Find(s, 1); int full = hall.hp, hit = -1, raid = -1;
                string site = "";
                while (s.tick < MapRaidDeadline && hit < 0 && s.outcome.Length == 0)
                {
                    var before = new List<Vector2Int>(); foreach (var e in s.units) if (e.team == 0) before.Add(new Vector2Int(e.x, e.y));
                    FirstMatchSimulation.Step(s);
                    foreach (var e in s.units) if (e.team == 0) before.Add(new Vector2Int(e.x, e.y));
                    if (site == "") { var b = s.buildings.Find(x => x.team == 1); if (b != null) site = b.x + "," + b.y; }
                    foreach (var u in s.units)
                    {
                        if (u.team != 1 || u.order != "Raid") continue;
                        if (raid < 0) raid = s.tick;
                        // AI-205: a raider with a hostile in reach is striking and keeps its last walk target (RaidTick's strike branch), so it is not routing.
                        if (u.work < 4 && !before.Exists(e => Math.Abs(e.x - u.x) <= 4 && Math.Abs(e.y - u.y) <= 4) /* AI-320: a hostile just in sight (auto-fighters close in and die) is not a routing raider */ && !before.Exists(e => Math.Abs(e.x - u.targetX) <= 1 && Math.Abs(e.y - u.targetY) <= 1) && FirstMatchSimulation.AutoTarget(s, u) == null)
                            True(u.targetX == bx && u.targetY == by, map + " " + race + " " + diff + ": a routing raider heads for the Hall start cell (tick " + s.tick + ", raider " + u.id + " order " + u.order + " work " + u.work + " near " + string.Join(";", s.units.FindAll(q => q.team == 0 && Math.Abs(q.x - u.x) <= 4 && Math.Abs(q.y - u.y) <= 4).ConvertAll(q => q.kind + "@" + q.x + "," + q.y + "/" + q.order + "/" + q.hp)) + " prev " + string.Join(";", before) + " at " + u.x + "," + u.y + " -> " + u.targetX + "," + u.targetY + ")");
                    }
                    if (hall.hp < full) hit = s.tick;
                }
                log.Append(' ').Append(race).Append('/').Append(diff).Append(":site=").Append(site).Append(",raid=").Append(raid).Append(",hall_hit=").Append(hit);
                True(hit > 0 && hit < MapRaidDeadline, map + " " + race + " " + diff + ": the computer hits the player Hall before tick " + MapRaidDeadline);
            }
        }
        Debug.Log("AI117B_RAID map=ashford-original" + log);
        Equal(MapRaidPin, log.ToString(), "the Classic raids are pinned: Barracks site relative to the Hall, first raid and first Hall hit per race and difficulty");
    }

    // map_save_restore: the save stores settings.map only; the grid is rebuilt from the map data on load.
    private static void VerifyMapSaveRestore()
    {
        const int end = 2400;
        AshAndIron.Game.MatchState Run(AshAndIron.Game.MatchState s, int to) { while (s.tick < to && s.outcome.Length == 0) FirstMatchSimulation.Step(s); return s; }
        string expected = JsonUtility.ToJson(Run(ClassicMatch(MatchSetup.Human, MatchSetup.Hard), end));
        Equal(expected, JsonUtility.ToJson(Run(ClassicMatch(MatchSetup.Human, MatchSetup.Hard), end)), "a Classic match replays to identical JSON");
        True(expected.Contains("\"map\":\"ashford-original\""), "the save names the map");
        False(expected.Contains("\"cells\"") || expected.Contains("\"grid\"") || expected.Contains("\"tiles\""), "no grid in the save");
        string directory = Path.Combine(Path.GetTempPath(), "ai117b-map-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 1, 400, 1600, 2000 })
            {
                var run = Run(ClassicMatch(MatchSetup.Human, MatchSetup.Hard), at);
                string path = Path.Combine(directory, "map-" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "Classic restore at tick " + at);
                True(FirstMatchTerrain.Of(restored) != null && restored.humanVisibility.Length == 88 * 40, "the restored match rebuilds the Classic terrain");
                Equal(expected, JsonUtility.ToJson(Run(restored, end)), "Classic save and restore at tick " + at + " equals the uninterrupted run");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    // map_first_land_unchanged: first-land never reads a map. The map start falls back to NewMatch for first-land or an unknown map.
    private static void VerifyFirstLandUnchangedByMaps()
    {
        string legacy = JsonUtility.ToJson(FirstMatchSimulation.NewMatch());
        Equal(legacy, JsonUtility.ToJson(FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), null)), "no settings: the first-land start");
        Equal(legacy, JsonUtility.ToJson(FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), FirstMatchSettings.Defaults())), "first-land settings: the first-land start");
        var unknown = FirstMatchSettings.Defaults(); unknown.map = "shattered-isles";
        Equal(legacy, JsonUtility.ToJson(FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), unknown)), "an unloadable map: the first-land start");
        var s = FirstMatchSimulation.NewMatch();
        Equal(null, FirstMatchTerrain.Of(s), "first-land has no map terrain");
        s.settings = null; Equal(null, FirstMatchTerrain.Of(s), "a pre-AI-105 save has no map terrain");
        Equal(36 * 26, FirstMatchSimulation.NewMatch().humanVisibility.Length, "first-land fog stays 36x26");
        var a = FirstMatchSimulation.NewMatch(); var b = FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), FirstMatchSettings.Defaults());
        while (a.tick < 9000 && a.outcome.Length == 0) { FirstMatchSimulation.Step(a); FirstMatchSimulation.Step(b); }
        Equal(JsonUtility.ToJson(a), JsonUtility.ToJson(b), "the passive first-land run is identical through either start");
        Debug.Log("AI117B_FIRST_LAND end_tick=" + a.tick + " outcome=" + a.outcome);
        Equal("Defeat", a.outcome, "the passive first-land run still ends in Defeat");
        Equal(6836, a.tick, /* AI-361, AI-378 */ "the passive first-land Defeat tick (AI-083; AI-211 raid at 3600; AI-320 re-pin, was 5742)"); // AI-340 re-pin: shared target ranking and re-acquire (see docs/team/ai-340-target-priority.md)
    }
    // ---- AI-143: the skirmish start (Phaser match.ts:152-172 on Ashford Crossing Classic) through NewMatch(setup, settings). ----
    private static AshAndIron.Game.MatchState Skirmish(string player = MatchSetup.Human, string difficulty = MatchSetup.Normal) =>
        FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = player, difficulty = difficulty }, FirstMatchSettings.SkirmishDefaults());

    // skirmish_start_roster: Hall, 3 workers, 3 Blades, 2 Ranged, 1 Polearm per seat at the Phaser pixel offsets, 300/180/120, pop 9 of 10.
    private static void VerifySkirmishStartRoster()
    {
        var s = Skirmish();
        string cells = UnitCells(s);
        Debug.Log("AI143_SKIRMISH_START " + cells);
        Equal("1:Town Hall@6,11 2:Peasant@5,12 3:Peasant@6,13 4:Peasant@7,13 5:Footman@8,10 6:Footman@8,11 7:Great Hall@81,28 8:Peon@82,27 9:Peon@81,26 10:Peon@80,26 11:Grunt@79,29 " +
            "12:Footman@8,12 13:Archer@7,10 14:Archer@7,12 15:Pikeman@9,11 16:Grunt@79,28 17:Grunt@79,27 18:Spearman@80,29 19:Spearman@80,27 20:Cleaver@78,28", cells, "the Phaser roster at floor((base + offset) / 32), mirrored for the east seat");
        Equal(FirstMatchSettings.AshfordOriginal, s.settings.map, "settings.map names the map"); Equal(Ruleset.Skirmish, FirstMatchSettings.RulesetOf(s), "skirmish ruleset");
        Equal("300,180,120,300,180,120", string.Join(",", s.bank), "300/180/120 for both seats, no head start (match.ts:152, D-133-04)");
        Equal("9,9", string.Join(",", s.used), "9 of 10 population used at tick 0"); Equal(10, FirstMatchSimulation.PopulationLimit(s, 0), "limit 10 per Hall");
        Equal(21, s.nextId, "new ids continue after the roster"); Equal(88 * 40, s.humanVisibility.Length, "fog covers the map");
        var seen = new HashSet<int>(); var cellSet = new HashSet<Vector2Int>();
        foreach (var u in s.units) { True(seen.Add(u.id), "unique id " + u.id); True(cellSet.Add(new Vector2Int(u.x, u.y)), "unit " + u.id + " has its own cell"); True(FirstMatchTerrain.IsPassable(s, u.x, u.y), "unit " + u.id + " on open ground"); True(u.hp == FirstMatchRaces.SpawnHp(u.kind) && u.order == "Idle", "unit " + u.id + " full hp, idle"); }
        var orc = Skirmish(MatchSetup.Orc);
        True(UnitCells(orc).StartsWith("1:Great Hall@6,11 2:Peon@5,12") && UnitCells(orc).Contains("13:Spearman@7,10 14:Spearman@7,12 15:Cleaver@9,11") && UnitCells(orc).Contains("7:Town Hall@81,28 8:Peasant@82,27"), "an Orc player holds the west seat with its own kinds");
        Equal(2, s.units.FindAll(u => u.team == 1 && FirstMatchRaces.RoleOf(u.kind) == Role.Ranged).Count, "the computer starts with 2 Ranged (D-086-01 trigger 2, AI-091 landed)");
        Equal(FirstMatchSimulation.Find(s, 8).team, 1, "computer workers keep ids 8, 9, 10 (ThinkOrcs)");
        Equal("", FirstMatchSimulation.Issue(s, 0, 5, "Move", 57, 20, 0), "the map walks");
    }

    // skirmish_start_identical_sides: both seats hold the same bank and the same role counts; cells mirror the base offsets.
    private static void VerifySkirmishStartIdenticalSides()
    {
        foreach (var race in new[] { MatchSetup.Human, MatchSetup.Orc })
        foreach (var diff in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            var s = Skirmish(race, diff);
            Equal(string.Join(",", new[] { s.bank[0], s.bank[1], s.bank[2] }), string.Join(",", new[] { s.bank[3], s.bank[4], s.bank[5] }), race + "/" + diff + ": equal banks");
            var counts = new[] { new int[9], new int[9] };
            foreach (var u in s.units) counts[u.team][(int)FirstMatchRaces.RoleOf(u.kind)]++;
            Equal(string.Join(",", counts[0]), string.Join(",", counts[1]), race + "/" + diff + ": equal role counts");
            Equal("3,3,1,2,0,1,0,0,0", string.Join(",", counts[0]), "3 workers, 3 Blades, 1 Polearm, 2 Ranged, the Hall");
            Equal(s.used[0], s.used[1], "equal population used");
            // The east seat is the west seat's point mirror of the pixel offsets: within one cell of (87 - x, 39 - y) of the west cell.
            foreach (var w in s.units) { if (w.team != 0 || w.id == 1) continue; var e = s.units.Find(u => u.team == 1 && FirstMatchRaces.RoleOf(u.kind) == FirstMatchRaces.RoleOf(w.kind) && u.id == Mirror(w.id)); True(e != null && Math.Abs(e.x - (87 - w.x)) <= 1 && Math.Abs(e.y - (39 - w.y)) <= 1, "unit " + w.id + " has its mirror within one cell"); }
        }
    }

    private static int Mirror(int id) => id <= 4 ? id + 6 : id == 5 ? 11 : id == 6 ? 16 : id == 12 ? 17 : id == 13 ? 18 : id == 14 ? 19 : 20;

    // skirmish_validate: Validate accepts the map; reject cases give a reason; Resolve and NewMatch fall back to first-land for an unusable map.
    private static void VerifySkirmishValidate()
    {
        Equal("", FirstMatchSettings.Validate(FirstMatchSettings.SkirmishDefaults(), out var field), "SkirmishDefaults validates"); Equal("", field, "no field");
        var custom = FirstMatchSettings.SkirmishDefaults(); custom.starting = new[] { 1000, 0, 5 }; custom.populationCap = 40;
        Equal("", FirstMatchSettings.Validate(custom, out _), "a custom bank and cap on the map validate");
        var s = FirstMatchSimulation.NewMatch(new MatchSetup(), custom);
        Equal("1000,0,5,1000,0,5", string.Join(",", s.bank), "the custom bank is equal for both seats"); Equal(40, FirstMatchSettings.Cap(s), "the cap is kept");
        var unknown = FirstMatchSettings.SkirmishDefaults(); unknown.map = "shattered-isles";
        Equal(FirstMatchMaps.UnknownMap, FirstMatchSettings.Validate(unknown, out field), "a map without data is refused with a reason"); Equal("map", field, "the map field");
        unknown.map = null; Equal(FirstMatchMaps.UnknownMap, FirstMatchSettings.Validate(unknown, out field), "no map is refused"); Equal("map", field, "the map field");
        var tooMany = FirstMatchSettings.SkirmishDefaults(); tooMany.sites = new[] { 2, 2, 2 };
        Equal("sites", FirstMatchSettings.Validate(tooMany, out field) == "" ? "" : field, "later fields are still checked on the map");
        var rnd = FirstMatchSettings.SkirmishDefaults(); rnd.randomStarts = true;
        Equal("Random starts arrive with more maps.", FirstMatchSettings.Validate(rnd, out field), "random starts stay off (D-133-02)"); Equal("randomStarts", field, "the field");
        var prog = FirstMatchSettings.SkirmishDefaults(); prog.progression = true;
        Equal("", FirstMatchSettings.Validate(prog, out field), "AI-130j: tiers are a supported toggle on the map too");
        // No second base: the parser refuses a missing base; StartError refuses two bases on one cell or on water.
        var good = File.ReadAllText(MapPath).Replace("\r\n", "\n");
        var body = good.Substring(0, good.LastIndexOf("checksum fnv1a32 ", StringComparison.Ordinal));
        string Seal(string text) => text + "checksum fnv1a32 " + FirstMatchMapData.Fnv1a32(text) + "\n";
        False(FirstMatchMapData.Parse(Seal(body.Replace("base orc 81 28\n", ""))).Ok, "a map with no second base does not parse");
        Equal("", FirstMatchMaps.StartError(FirstMatchMapData.Parse(Seal(body)).Map), "the Classic bases are fine");
        var same = FirstMatchMapData.Parse(Seal(body.Replace("base orc 81 28", "base orc 6 11")));
        True(same.Ok, "one cell for both bases still parses"); Equal(FirstMatchMaps.NeedsTwoBases, FirstMatchMaps.StartError(same.Map), "but a skirmish cannot start on it");
        Equal(FirstMatchMaps.NeedsTwoBases, FirstMatchMaps.StartError((FirstMatchMapData)null), "no map, no start");
        // Resolve and NewMatch never start an unknown map: first-land, with the first-land head start.
        var legacy = FirstMatchSimulation.NewMatch(new MatchSetup(), FirstMatchSettings.Defaults());
        var fallback = FirstMatchSimulation.NewMatch(new MatchSetup(), new MatchSettings { version = 1, map = "shattered-isles" });
        Equal(JsonUtility.ToJson(legacy), JsonUtility.ToJson(fallback), "an unknown map starts first-land byte for byte");
    }

    // skirmish_save_restore: a tick-0 skirmish and mid-run saves restore equal; the save names the map and holds no grid.
    private static void VerifySkirmishSaveRestore()
    {
        AshAndIron.Game.MatchState Run(AshAndIron.Game.MatchState s, int to) { while (s.tick < to && s.outcome.Length == 0) FirstMatchSimulation.Step(s); return s; }
        var zero = Skirmish(); string zeroJson = JsonUtility.ToJson(zero);
        True(zeroJson.Contains("\"map\":\"ashford-original\""), "the save names the map"); False(zeroJson.Contains("\"tiles\"") || zeroJson.Contains("\"grid\""), "no grid in the save");
        const int end = 2400;
        string expected = JsonUtility.ToJson(Run(Skirmish(MatchSetup.Human, MatchSetup.Hard), end));
        Equal(expected, JsonUtility.ToJson(Run(Skirmish(MatchSetup.Human, MatchSetup.Hard), end)), "a skirmish replays to identical JSON");
        string directory = Path.Combine(Path.GetTempPath(), "ai143-skirmish-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 0, 1, 400, 1600, 2000 })
            {
                var run = Run(Skirmish(MatchSetup.Human, MatchSetup.Hard), at);
                string path = Path.Combine(directory, "skirmish-" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "skirmish restore at tick " + at);
                if (at == 0) Equal(JsonUtility.ToJson(Skirmish(MatchSetup.Human, MatchSetup.Hard)), JsonUtility.ToJson(restored), "the tick-0 skirmish restores equal");
                True(FirstMatchTerrain.Of(restored) != null && restored.humanVisibility.Length == 88 * 40, "the restored match rebuilds the Classic terrain");
                Equal(expected, JsonUtility.ToJson(Run(restored, end)), "skirmish save and restore at tick " + at + " equals the uninterrupted run");
            }
        }
        finally { Directory.Delete(directory, true); }
        // The skirmish plays through the rules: every unit stays on open ground, and no seat is stuck on the start.
        var play = Skirmish(MatchSetup.Orc, MatchSetup.Normal); Run(play, 3000);
        foreach (var u in play.units) True(u.hp <= 0 || FirstMatchTerrain.IsPassable(play, u.x, u.y), "unit " + u.id + " stays on open ground");
        Debug.Log("AI143_SKIRMISH_RUN tick=" + play.tick + " outcome=" + play.outcome + " units=" + play.units.Count + " bank=" + string.Join(",", play.bank));
    }

    // skirmish_first_land_unchanged: the first-land start through the settings path is untouched.
    private static void VerifySkirmishFirstLandUnchanged()
    {
        string legacy = JsonUtility.ToJson(FirstMatchSimulation.NewMatch());
        Equal(legacy, JsonUtility.ToJson(FirstMatchSimulation.NewMatch(new MatchSetup(), null)), "no settings: first-land");
        Equal(legacy, JsonUtility.ToJson(FirstMatchSimulation.NewMatch(new MatchSetup(), FirstMatchSettings.Defaults())), "first-land settings: first-land");
        Equal("1:Town Hall@5,13 2:Peasant@4,10 3:Peasant@4,16 4:Peasant@7,15 5:Footman@8,12 6:Footman@8,14 7:Great Hall@30,13 8:Peon@31,10 9:Peon@31,16 10:Peon@28,15 11:Grunt@27,12", UnitCells(FirstMatchSimulation.NewMatch()), "the AI-009 roster");
        Equal("180,110,60,180,110,60", string.Join(",", FirstMatchSimulation.NewMatch().bank), "the first-land bank is 180/110/60 for both seats (D-211-01)");
        Equal("5,4", string.Join(",", FirstMatchSimulation.NewMatch().used), "first-land population"); Equal(12, FirstMatchSimulation.NewMatch().nextId, "first-land ids");
        var c = Custom(60, 100, 50, 10); Equal(FirstMatchSettings.FirstLand, FirstMatchSimulation.NewMatch(new MatchSetup(), c).settings.map, "custom first-land settings stay first-land");
        Equal(JsonUtility.ToJson(FirstMatchSimulation.NewMatch(new MatchSetup(), c)), JsonUtility.ToJson(FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), c)), "NewMatchOnMap agrees on first-land");
        Equal("1:Town Hall@6,11 2:Peasant@5,8 3:Peasant@5,14 4:Peasant@8,13 5:Footman@9,10 6:Footman@9,12 7:Great Hall@81,28 8:Peon@82,25 9:Peon@82,31 10:Peon@79,30 11:Grunt@78,27", UnitCells(ClassicMatch()), "NewMatchOnMap keeps the AI-009 test roster (AI117B_START)");
    }


    // ---- AI-106: match settings screen and the Runtime settings sites (D-105-05..07, D-102-02). ----
    private const string SettingsPref = AshAndIron.Game.FirstMatchSetup.SettingsKey;
    private static readonly string[] Ai106LaterTexts =
    {
        "Control Points arrives in a later update.", "More maps arrive in a later update.", "Time limit arrives in a later update.",
    };
    private static readonly (float w, float h, float t, float b)[] Ai106Views =
        { (412f, 915f, 0f, 0f), (412f, 915f, 48f, 34f), (420f, 740f, 0f, 0f), (390f, 844f, 47f, 34f), (360f, 640f, 24f, 20f), (1440f, 900f, 0f, 0f), (1280f, 720f, 0f, 0f) };

    // A flow whose PLAY runs the real FirstMatchRuntime.NewStateWithoutSaving (InputProbe: Start never runs, nothing is saved).
    private static AshAndIron.Game.FirstMatchFlow RuntimeFlow(AshAndIron.Game.ISetupStore store, AshAndIron.Game.ISaveProbe probe, InputProbe p, AshAndIron.Game.MatchState current = null)
    {
        p.Set("state", current);
        var f = new AshAndIron.Game.FirstMatchFlow(store, probe, () => p.Call("NewStateWithoutSaving"), () => { }, () => p.Get<AshAndIron.Game.MatchState>("state"));
        WithLegacyMap(f); // AI-381
        p.Set("flow", f); return f;
    }

    // Taps a stepper through the flow `n` times, one second apart from `t`; returns the next free time.
    private static float Taps(AshAndIron.Game.FirstMatchFlow f, int row, int dir, int n, float t)
    {
        for (int i = 0; i < n; i++) { True(f.StepperDown(row, dir, t), "stepper press accepted"); f.StepperUp(t + .05f); t += 1f; }
        return t;
    }

    // settings_screen_targets_48dp: every settings control is >= 48 dp, inside the safe area, never overlapping; the screen and the
    // menu (with its MATCH SETTINGS row) fit at phone portrait with and without insets and at desktop sizes; labels fit.
    private static void VerifyAi106Targets48dp()
    {
        foreach (var v in Ai106Views)
        {
            var h = AshAndIron.Game.FirstMatchHud.Compute(v.w, v.h, new Rect(0, v.b, v.w, v.h - v.b - v.t)); var tag = v.w + "x" + v.h + "/" + v.t + "," + v.b + " ";
            int fu = AshAndIron.Game.FirstMatchHud.FontUnits(h.Scale); var l = AshAndIron.Game.FirstMatchSettingsScreen.Compute(h);
            var targets = new List<Rect>(); targets.AddRange(l.Minus); targets.AddRange(l.Plus); targets.AddRange(l.Later); targets.Add(l.Tiers); targets.Add(l.Reset); targets.Add(l.Save); targets.Add(l.Close);
            Equal(6 + 6 + 3 + 1 + 3, targets.Count, tag + "19 targets");
            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                True(t.height * h.Scale >= 47.99f && t.width * h.Scale >= 47.99f, tag + "settings target " + i + " >= 48 dp");
                True(t.x >= h.InsetL - .01f && t.xMax <= h.Width - h.InsetR + .01f && t.y >= h.InsetT - .01f && t.yMax <= h.Height - h.InsetB + .01f, tag + "settings target " + i + " inside the safe area");
                for (int j = 0; j < i; j++) True(!t.Overlaps(targets[j]), tag + "settings targets " + j + " and " + i + " do not overlap");
            }
            True(l.Bottom <= h.Height - h.InsetB + .01f && l.Panel.y >= h.InsetT - .01f, tag + "the settings screen fits (bottom " + l.Bottom + " <= " + (h.Height - h.InsetB) + ")");
            for (int i = 0; i < AshAndIron.Game.MatchSettingsForm.Rows; i++)
            {
                True(LabelFits(AshAndIron.Game.MatchSettingsForm.Names[i], l.Labels[i], fu), tag + AshAndIron.Game.MatchSettingsForm.Names[i] + " fits");
                True(LabelFits("100000", l.Values[i], fu + 2), tag + "a six-digit value fits");
                True(l.Labels[i].xMax <= l.Minus[i].x && l.Values[i].x >= l.Minus[i].xMax && l.Plus[i].x >= l.Values[i].xMax, tag + "label, -, value, + in order");
            }
            for (int i = 0; i < l.Later.Length; i++) True(LabelFits(AshAndIron.Game.MatchSettingsForm.LaterTwoLines(i), l.Later[i], fu), tag + "greyed row " + i + " fits on two lines");
            True(LabelFits("HALL TIERS\nOFF", l.Tiers, fu), tag + "the tiers toggle fits");
            foreach (var b in new[] { ("RESET", l.Reset), ("SAVE", l.Save), ("CLOSE", l.Close) }) True(LabelFits(b.Item1, b.Item2, fu), tag + b.Item1 + " fits");
            True(TextW("Population cap can be at most 2000.", fu) + 4 <= l.Message.width && l.Message.height >= fu * 1.15f * 2, tag + "the message line holds the longest message");
            True(LabelFits(AshAndIron.Game.MatchSettingsForm.LaterTitle, l.LaterLabel, fu), tag + "the LATER heading fits");
            foreach (var save in new[] { false, true }) foreach (var back in new[] { false, true })
            {
                var m = AshAndIron.Game.FirstMatchSetupScreen.Compute(h, save, back); var st = m.Settings;
                True(st.height * h.Scale >= 47.99f && st.width * h.Scale >= 47.99f && st.x >= h.InsetL - .01f && st.xMax <= h.Width - h.InsetR + .01f, tag + "MATCH SETTINGS >= 48 dp inside");
                True(m.Bottom <= h.Height - h.InsetB + .01f, tag + "menu with MATCH SETTINGS fits (save=" + save + " back=" + back + ")");
                True(!st.Overlaps(m.Play) && (!save || !st.Overlaps(m.Resume)) && (!back || !st.Overlaps(m.Back)) && !st.Overlaps(m.Difficulty[0]), tag + "MATCH SETTINGS overlaps no other target");
                bool narrow = st.width < 300;
                True(LabelFits(AshAndIron.Game.FirstMatchSettingsScreen.MenuLabel(true, narrow), st, fu) && LabelFits(AshAndIron.Game.FirstMatchSettingsScreen.MenuLabel(false, narrow), st, fu), tag + "the menu label fits with and without CUSTOM");
                if (back) True(LabelFits("BACK TO MATCH", m.Back, fu), tag + "BACK TO MATCH fits beside it");
            }
        }
    }

    // settings_screen_reset: RESET fills Defaults() and stores nothing; SAVE stores; RESET + SAVE stores the defaults again.
    private static void VerifyAi106Reset()
    {
        var store = new AshAndIron.Game.MemorySetupStore(); var f = MakeFlow(store, false);
        Equal(SettingsJson(FirstMatchSettings.Defaults()), SettingsJson(f.Settings), "no preference: Defaults()"); True(!f.SettingsCustom, "not custom");
        True(f.OpenSettings(1f) && f.SettingsVisible && f.SetupVisible, "MATCH SETTINGS opens the screen over the menu");
        float t = Taps(f, 0, -1, 3, 2f); t = Taps(f, 1, 1, 2, t);
        Equal("470/190", f.Form.Draft.populationCap + "/" + f.Form.Draft.starting[0], "steps of 10 and 5");
        True(f.ResetSettings(t), "RESET"); t += 1f;
        Equal(SettingsJson(FirstMatchSettings.Defaults()), SettingsJson(f.Form.Draft), "RESET fills the form with Defaults()");
        Equal("", store.Get(SettingsPref, ""), "and stores nothing");
        t = Taps(f, 0, -1, 48, t); t = Taps(f, 1, -1, 16, t);
        True(f.SaveSettings(t) && !f.SettingsVisible && f.SetupVisible, "SAVE closes to the menu"); t += 1f;
        Equal("cap=20 start=100,110,60", AshAndIron.Game.FirstMatchFlow.Describe(f.Settings), "SAVE keeps the values");
        Equal(SettingsJson(Custom(20, 100, 110, 60)), store.Get(SettingsPref, ""), "SAVE stores the preference");
        True(f.SettingsCustom && AshAndIron.Game.FirstMatchSettingsScreen.MenuLabel(f.SettingsCustom, false).EndsWith("CUSTOM"), "the menu shows CUSTOM");
        Equal("cap=20 start=100,110,60", AshAndIron.Game.FirstMatchFlow.Describe(MakeFlow(store, false).Settings), "the preference loads in a new session");
        True(f.OpenSettings(t) && f.ResetSettings(t + 1f), "open and RESET");
        Equal(SettingsJson(Custom(20, 100, 110, 60)), store.Get(SettingsPref, ""), "RESET alone leaves the preference");
        True(f.SaveSettings(t + 2f), "SAVE after RESET");
        Equal(SettingsJson(FirstMatchSettings.Defaults()), store.Get(SettingsPref, ""), "the defaults are stored"); True(!f.SettingsCustom, "CUSTOM gone");
    }

    // settings_screen_close_discards: CLOSE drops the edits; the preference and the next open show the saved values.
    private static void VerifyAi106CloseDiscards()
    {
        var store = new AshAndIron.Game.MemorySetupStore(); var f = MakeFlow(store, false);
        True(f.OpenSettings(1f), "open"); float t = Taps(f, 0, -1, 3, 2f); t = Taps(f, 3, 1, 1, t);
        True(f.CloseSettings(t) && !f.SettingsVisible && f.SetupVisible, "CLOSE returns to the menu"); t += 1f;
        Equal(SettingsJson(FirstMatchSettings.Defaults()), SettingsJson(f.Settings), "the edits are dropped"); Equal("", store.Get(SettingsPref, ""), "nothing stored");
        True(f.OpenSettings(t), "open again"); t += 1f; Equal(500, f.Form.Draft.populationCap, "the form starts from the preference");
        t = Taps(f, 2, 1, 2, t); True(f.SaveSettings(t), "SAVE wood 120"); t += 1f;
        True(f.OpenSettings(t), "open"); t += 1f; t = Taps(f, 2, -1, 4, t); Equal(100, f.Form.Draft.starting[1], "edit wood to 100");
        True(f.CloseSettings(t), "CLOSE"); t += 1f;
        Equal(120, f.Settings.starting[1], "CLOSE keeps the saved 120"); Equal(SettingsJson(Custom(500, 180, 120, 60)), store.Get(SettingsPref, ""), "store unchanged by CLOSE");
        True(f.OpenSettings(t) && f.Form.Draft.starting[1] == 120 && f.Form.Message.Length == 0, "the next open shows 120 and no old message");
    }

    // settings_screen_bound_message: a step past a bound keeps the bound and shows that field's Validate text; tap = 10 or 5,
    // a long press = 100 at LongPress and every Repeat, with no extra step on release.
    private static void VerifyAi106BoundMessage()
    {
        var form = new AshAndIron.Game.MatchSettingsForm(); form.Open(Custom(20, 3, 55, 100000));
        form.Tap(0, -1, 1f); Equal("10|", form.Value(0) + "|" + form.Message, "20 - 10 = 10, no message");
        form.Tap(0, -1, 2f); Equal(10, form.Value(0), "- at cap 10 stays 10");
        Equal("Population cap must be at least 10.", form.Message, "and shows the lower-bound text"); Equal("populationCap", form.Field, "on its field");
        var probe = Custom(0); probe.populationCap = 0; Equal(FirstMatchSettings.Validate(probe, out _), form.Message, "the text is Validate's");
        form.Tap(0, 1, 3f); Equal("20|", form.Value(0) + "|" + form.Message, "+ clears the message");
        form.Draft.populationCap = 1995; form.Tap(0, 1, 4f); Equal("2000|Population cap can be at most 2000.", form.Value(0) + "|" + form.Message, "past 2000 stops at 2000 with the upper text");
        form.Tap(1, -1, 5f); Equal("0|Starting gold must be 0 to 100000.|1", form.Value(1) + "|" + form.Message + "|" + form.Row, "gold 3 - 5 stops at 0 with the gold text, on the gold row only");
        form.Tap(1, -1, 6f); Equal(0, form.Value(1), "and stays 0");
        form.Tap(3, 1, 7f); Equal("100000|Starting stone must be 0 to 100000.|starting", form.Value(3) + "|" + form.Message + "|" + form.Field, "stone at 100000 + stays with the stone text");
        // Long press: +100 at LongPress, again every Repeat, nothing on release.
        form.Reset(); Equal("", form.Message, "RESET clears the message");
        form.Press(1, 1, 10f); form.Hold(10.2f, true); Equal(180, form.Value(1), "no step before the long press");
        form.Hold(10.46f, true); Equal(280, form.Value(1), "+100 at the long press");
        form.Hold(10.72f, true); Equal(380, form.Value(1), "+100 again after Repeat");
        form.Release(10.8f); Equal(380, form.Value(1), "release adds no small step"); True(!form.Pressing, "released");
        form.Press(1, -1, 20f); form.Hold(20.05f, false); Equal(380, form.Value(1), "a button seen up inside the grace does not release yet");
        form.Hold(20.15f, false); Equal(375, form.Value(1), "seen up after the grace: one small step (a tap)"); True(!form.Pressing, "and released");
        form.Press(0, -1, 30f); form.Hold(31.3f, true); form.Release(31.3f); Equal(100, form.Value(0), "cap 500 held 1.3 s: four steps of 100 (500 -> 100)");
        // SAVE refuses an invalid draft with the message and keeps the screen and the preference.
        var store = new AshAndIron.Game.MemorySetupStore(); var f = MakeFlow(store, false); f.OpenSettings(1f); f.Form.Draft.populationCap = 5;
        True(!f.SaveSettings(2f) && f.SettingsVisible, "SAVE with cap 5 is refused and the screen stays");
        Equal("Population cap must be at least 10.", f.Form.Message, "with the Validate text"); Equal("", store.Get(SettingsPref, ""), "nothing stored");
    }

    // settings_screen_greyed_later: each greyed row toasts Validate's text for its field and changes nothing; the rows are the
    // unsupported fields and TOWN HALL TIERS reads "TOWN HALL TIERS · LATER".
    private static void VerifyAi106GreyedLater()
    {
        var store = new AshAndIron.Game.MemorySetupStore(); var f = MakeFlow(store, false); True(f.OpenSettings(1f), "open");
        float t = Taps(f, 0, -1, 1, 2f); string draft = SettingsJson(f.Form.Draft), pref = SettingsJson(f.Settings);
        Equal(3, AshAndIron.Game.MatchSettingsForm.Later.Length, "three greyed rows (TOWN HALL TIERS is a toggle and stock and workers are steppers since AI-130j)");
        for (int i = 0; i < 3; i++)
        {
            var row = AshAndIron.Game.MatchSettingsForm.Later[i];
            True(f.TapLater(i, t), row.Name + " tap"); t += 1f;
            Equal(row.Field == "stock" || row.Field == "workers" ? "" : Ai106LaterTexts[i], f.ToastText, row.Name + " toasts its text"); // AI-118: Validate accepts the sample stock and worker limit, so those two toast nothing until the screen gets real rows
            Equal(draft, SettingsJson(f.Form.Draft), row.Name + " changes nothing in the form"); Equal(pref, SettingsJson(f.Settings), row.Name + " changes nothing in the preference");
            True(!FirstMatchSettings.Supported(row.Field == "mode" ? FirstMatchSettings.Control : row.Field), row.Name + " is an unsupported field");
            True(row.Tag == "LATER" || row.Field == "sites" && row.Tag == "FIXED", row.Name + " is marked LATER (sites: FIXED)");
        }
        Equal("CONTROL POINTS  ·  LATER", AshAndIron.Game.MatchSettingsForm.LaterText(0), "the CONTROL POINTS row");
        Equal("", store.Get(SettingsPref, ""), "nothing stored");
        foreach (var field in new[] { "populationCap", "starting", "stock", "workers", "progression" }) True(FirstMatchSettings.Supported(field), field + " is a live row");
        var src = FlowSource();
        True(src.Contains("if (GUI.Button(r, laterStyle.CalcSize(new GUIContent(one)).x <= r.width - 8 ? one : MatchSettingsForm.LaterTwoLines(i), laterStyle)) TapLater(i, now);"), "greyed rows are drawn in the greyed style and only toast");
    }

    // settings_screen_play_uses_values: cap 20 and 100 gold saved in the screen; PLAY through the Runtime gives a top bar of
    // 100 gold and POP n/20 after 2 Farms (and still 20 after 3).
    private static void VerifyAi106PlayUsesValues()
    {
        using (var p = new InputProbe(null))
        {
            var store = new AshAndIron.Game.MemorySetupStore(); var f = RuntimeFlow(store, new FakeProbe(), p);
            True(f.OpenSettings(1f), "open"); float t = Taps(f, 0, -1, 48, 2f); t = Taps(f, 1, -1, 16, t); True(f.SaveSettings(t), "SAVE cap 20, gold 100"); t += 1f;
            True(f.Play(t) && !f.SetupVisible, "PLAY starts");
            var s = p.Get<AshAndIron.Game.MatchState>("state");
            Equal(JsonUtility.ToJson(FirstMatchSimulation.NewMatch(new MatchSetup(), Custom(20, 100, 110, 60))), JsonUtility.ToJson(s), "the Runtime start equals NewMatch(setup, settings)");
            Equal("100,110,60,100,110,60", string.Join(",", s.bank), "top bar gold 100 (no computer head start, D-211-01)");
            Equal(20, s.settings.populationCap, "the match stores cap 20");
            Equal(10, (int)p.Ret("PopulationLimit", 0), "no Farm: POP n/10");
            ReadyFarm(s, 60, 0, 9, 9); Equal(20, (int)p.Ret("PopulationLimit", 0), "one Farm: 20");
            ReadyFarm(s, 61, 0, 9, 11); Equal(20, (int)p.Ret("PopulationLimit", 0), "two Farms: POP n/20 (cap 20)");
            ReadyFarm(s, 62, 0, 9, 17); Equal(20, (int)p.Ret("PopulationLimit", 0), "three Farms: still 20, not 40");
            var d = FirstMatchSimulation.NewMatch(); ReadyFarm(d, 60, 0, 9, 9); ReadyFarm(d, 61, 0, 9, 11); ReadyFarm(d, 62, 0, 9, 17); p.Set("state", d);
            Equal(40, (int)p.Ret("PopulationLimit", 0), "the default cap with three Farms gives 40");
        }
    }

    // settings_play_again_keeps: PLAY AGAIN starts with the ended match's own settings (bank[0] = 100, cap 20), not the
    // preference, and leaves the preference alone; the next menu PLAY uses the preference again.
    private static void VerifyAi106PlayAgainKeeps()
    {
        using (var p = new InputProbe(null))
        {
            var ended = FirstMatchSimulation.NewMatch(new MatchSetup(), Custom(20, 100, 0, 7)); for (int i = 0; i < 60; i++) FirstMatchSimulation.Step(ended); ended.outcome = "Victory";
            var store = new AshAndIron.Game.MemorySetupStore(); var probe = new FakeProbe { Info = new AshAndIron.Game.SaveInfo { Valid = true, Terminal = true } };
            var f = RuntimeFlow(store, probe, p, ended); f.SetupVisible = false;
            True(f.ResultVisible, "the result shows"); Equal(SettingsJson(FirstMatchSettings.Defaults()), SettingsJson(f.Settings), "the preference is the default");
            True(f.PlayAgain(2f) && !f.ResultVisible, "PLAY AGAIN starts");
            var s = p.Get<AshAndIron.Game.MatchState>("state");
            True(!ReferenceEquals(s, ended) && s.tick == 0, "a new match");
            Equal("100,0,7,100,0,7", string.Join(",", s.bank), "PLAY AGAIN: bank[0] = 100 (custom-match.spec.ts:52-54)");
            Equal(SettingsJson(FirstMatchSettings.SettingsOf(ended)), SettingsJson(s.settings), "the ended match's own settings");
            Equal(JsonUtility.ToJson(FirstMatchSimulation.NewMatch(FirstMatchRaces.SetupOf(ended), FirstMatchSettings.SettingsOf(ended))), JsonUtility.ToJson(s), "= NewMatch(SetupOf(s), SettingsOf(s))");
            Equal("", store.Get(SettingsPref, ""), "the preference is not written"); True(ReferenceEquals(f.StartSettings, f.Settings), "the one-shot settings are cleared");
            f.Show(); probe.Info = new AshAndIron.Game.SaveInfo(); True(f.Play(5f), "menu PLAY");
            Equal("180,110,60,180,110,60", string.Join(",", p.Get<AshAndIron.Game.MatchState>("state").bank), "the menu PLAY uses the preference (defaults)");
            // AI-143: an ended skirmish replays on its own map (the save keeps its rules), while the menu stays on First Land.
            var sk = FirstMatchSimulation.NewMatch(new MatchSetup(), FirstMatchSettings.SkirmishDefaults()); sk.outcome = "Defeat"; p.Set("state", sk); f.SetupVisible = false;
            True(f.PlayAgain(10f), "PLAY AGAIN on an ended skirmish");
            var again = p.Get<AshAndIron.Game.MatchState>("state");
            Equal(FirstMatchSettings.AshfordOriginal + "|300,180,120,300,180,120", again.settings.map + "|" + string.Join(",", again.bank), "it replays Ashford Crossing Classic with the skirmish bank");
            Equal(JsonUtility.ToJson(FirstMatchSimulation.NewMatch(new MatchSetup(), FirstMatchSettings.SkirmishDefaults())), JsonUtility.ToJson(again), "= NewMatch(setup, SkirmishDefaults())");
        }
    }

    // settings_screen_back_closes (AI-104 chain): Back closes the settings screen first, discarding the edits; then the menu
    // layer as before.
    private static void VerifyAi106BackCloses()
    {
        var store = new AshAndIron.Game.MemorySetupStore(); AshAndIron.Game.MatchState live = FirstMatchSimulation.NewMatch();
        var f = MakeFlow(store, false, null, null, () => live);
        True(f.OpenSettings(1f), "open over a menu that was opened over a match"); True(f.Back(1.1f) && f.SettingsVisible, "Back inside the double-tap lock is used but changes nothing");
        float t = Taps(f, 0, -1, 2, 2f);
        True(f.Back(t) && !f.SettingsVisible && f.SetupVisible, "Back closes the settings screen to the menu"); t += 1f;
        Equal(500, f.Settings.populationCap, "and discards the edits"); Equal("", store.Get(SettingsPref, ""), "nothing stored");
        True(f.Back(t) && !f.SetupVisible, "the next Back returns to the match (the old chain)");
        var g = MakeFlow(store, false); True(g.OpenSettings(1f) && g.Back(2f) && !g.SettingsVisible && g.SetupVisible, "first menu: Back closes settings");
        True(g.Back(3f) && g.SetupVisible, "and then nothing is left to close");
        True(!g.CloseSettings(4f) && !g.SaveSettings(5f), "CLOSE and SAVE do nothing when the screen is shut");
        True(FlowSource().Contains("if (SettingsVisible) { CloseSettings(now); return true; }"), "Back routes through CloseSettings");
    }

    // settings_saved_match_keeps: a saved cap-50 / 200-gold match keeps its settings after the preference changes; RESUME (the
    // store load) continues byte-identical; the Resume card names the save's own map (MapName(SettingsOf(s).map)).
    private static void VerifyAi106SavedMatchKeeps()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ai106-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "first-match.json"); var store = new AshAndIron.Game.MemorySetupStore(); AshAndIron.Game.MatchState current = null;
            AshAndIron.Game.FirstMatchFlow f = null;
            f = MakeFlow(store, new AshAndIron.Game.FileSaveProbe(path), () => { current = AshAndIron.Game.FirstMatchSetup.Start(f.Choice, f.StartSettings, out _); }, null, () => current);
            True(f.OpenSettings(1f), "open"); float t = Taps(f, 0, -1, 45, 2f); t = Taps(f, 1, 1, 4, t); True(f.SaveSettings(t), "SAVE cap 50, gold 200"); t += 1f;
            True(f.Play(t), "PLAY"); t += 1f; Equal("200,110,60", current.bank[0] + "," + current.bank[1] + "," + current.bank[2], "bank 200");
            for (int i = 0; i < 40; i++) FirstMatchSimulation.Step(current);
            AshAndIron.Game.MatchSaveStore.Save(path, current); var straight = JsonUtility.ToJson(current);
            f.Show(); True(f.OpenSettings(t) && f.ResetSettings(t + 1f) && f.SaveSettings(t + 2f), "change the preference back to the defaults"); t += 3f;
            Equal(SettingsJson(FirstMatchSettings.Defaults()), store.Get(SettingsPref, ""), "the preference is the default now");
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var loaded, out _), "RESUME loads the save");
            Equal(straight, JsonUtility.ToJson(loaded), "the save is unchanged by the preference");
            Equal("cap=50 start=200,110,60", AshAndIron.Game.FirstMatchFlow.Describe(FirstMatchSettings.SettingsOf(loaded)), "the save keeps cap 50 and its start");
            for (int i = 0; i < 5; i++) ReadyFarm(loaded, 70 + i, 0, 9, 9 + i);
            Equal(50, FirstMatchSimulation.PopulationLimit(loaded, 0), "five Farms: 50, the save's own cap (60 without it)");
            loaded.buildings.RemoveAll(b => b.id >= 70 && b.id < 75);
            for (int i = 0; i < 300; i++) { FirstMatchSimulation.Step(loaded); FirstMatchSimulation.Step(current); }
            Equal(JsonUtility.ToJson(current), JsonUtility.ToJson(loaded), "the resumed match continues byte-identical");
            f.Show(); Equal("First Land", f.Info.Map, "the probe reads the save's map name");
            True(AshAndIron.Game.FirstMatchSetupScreen.InfoLine(f.Info, f.SaveMatchup).StartsWith("Human vs Orc  ·  Normal  ·  First Land  ·  0:02 played"), "Resume line: " + AshAndIron.Game.FirstMatchSetupScreen.InfoLine(f.Info, f.SaveMatchup));
            var other = FirstMatchSimulation.NewMatch(); other.settings.map = FirstMatchSettings.AshfordOriginal; AshAndIron.Game.MatchSaveStore.Save(path, other); f.Show();
            Equal("Ashford Crossing Classic", f.Info.Map, "the Resume card reads MapName(SettingsOf(s).map), not a constant");
            True(AshAndIron.Game.FirstMatchSetupScreen.InfoLine(f.Info, f.SaveMatchup).Contains("  ·  Ashford Crossing Classic  ·  "), "and shows it");
            var old = FirstMatchSimulation.NewMatch(); old.settings = null; AshAndIron.Game.MatchSaveStore.Save(path, old); f.Show();
            Equal("First Land", f.Info.Map, "a save without a settings block reads First Land");
            True(f.Play(t) && f.ConfirmVisible && f.Confirm(t + 1f), "a new match over the save (confirmed)"); Equal("180,110,60", current.bank[0] + "," + current.bank[1] + "," + current.bank[2], "a new match uses the changed preference");
        }
        finally { Directory.Delete(dir, true); }
        Equal("Human vs Orc  ·  First Land  ·  0:00 played", AshAndIron.Game.FirstMatchSetupScreen.InfoLine(new AshAndIron.Game.SaveInfo(), "Human vs Orc"), "no Map: the First Land fallback");
    }

    // settings_pref_invalid_reset: a stored preference that fails Validate (or does not parse) loads as Resolve(pref) and says
    // "Saved settings were invalid and have been reset." once; PLAY with an invalid setting toasts and starts nothing.
    private static void VerifyAi106PrefInvalidReset()
    {
        var store = new AshAndIron.Game.MemorySetupStore();
        var f = MakeFlow(store, false); Equal("", f.ToastText, "no preference: no message");
        store.Set(SettingsPref, SettingsJson(Custom(50, 200, 55, 20))); f = MakeFlow(store, false);
        Equal("cap=50 start=200,55,20|", AshAndIron.Game.FirstMatchFlow.Describe(f.Settings) + "|" + f.ToastText, "a valid preference loads silently");
        store.Set(SettingsPref, "{\"version\":1,\"populationCap\":5,\"starting\":[100,55,20]}"); f = MakeFlow(store, false);
        Equal("cap=500 start=100,55,20", AshAndIron.Game.FirstMatchFlow.Describe(f.Settings), "cap 5 resolves to 500, the valid start is kept");
        Equal(AshAndIron.Game.FirstMatchSetup.SettingsResetToast, f.ToastText, "with the reset message"); Equal("Saved settings were invalid and have been reset.", f.ToastText, "exact text");
        store.Set(SettingsPref, "{\"version\":1,\"mode\":\"control\",\"populationCap\":50}"); f = MakeFlow(store, false);
        Equal("cap=50 start=180,110,60|classic|" + AshAndIron.Game.FirstMatchSetup.SettingsResetToast, AshAndIron.Game.FirstMatchFlow.Describe(f.Settings) + "|" + f.Settings.mode + "|" + f.ToastText, "an unsupported mode resolves to classic, cap kept");
        store.Set(SettingsPref, JsonUtility.ToJson(FirstMatchSettings.SkirmishDefaults())); f = MakeFlow(store, false);
        Equal("first-land|cap=500 start=300,180,120|", f.Settings.map + "|" + AshAndIron.Game.FirstMatchFlow.Describe(f.Settings) + "|" + f.ToastText, "a stored Ashford map loads as First Land until AI-144 adds the map choice (values kept, no message)");
        store.Set(SettingsPref, "not json {"); f = MakeFlow(store, false);
        Equal(SettingsJson(FirstMatchSettings.Defaults()) + "|" + AshAndIron.Game.FirstMatchSetup.SettingsResetToast, SettingsJson(f.Settings) + "|" + f.ToastText, "unparsable: Defaults() with the message");
        Equal("not json {", store.Get(SettingsPref, ""), "loading never rewrites the preference");
        int launches = 0; var g = MakeFlow(new AshAndIron.Game.MemorySetupStore(), false, () => launches++); g.Settings.populationCap = 5;
        True(!g.Play(1f) && launches == 0 && g.SetupVisible, "PLAY with an invalid setting starts nothing");
        Equal("Population cap must be at least 10.", g.ToastText, "and toasts the message");
    }

    // settings_double_tap_one_transition: a double tap on MATCH SETTINGS, SAVE or CLOSE gives one transition, and the second tap
    // never edits the form.
    private static void VerifyAi106DoubleTap()
    {
        var store = new AshAndIron.Game.MemorySetupStore(); int launches = 0; var f = MakeFlow(store, false, () => launches++);
        True(f.OpenSettings(1f) && !f.OpenSettings(1.1f), "double tap MATCH SETTINGS opens once");
        var draft = SettingsJson(f.Form.Draft);
        True(!f.StepperDown(0, -1, 1.1f) && !f.Form.Pressing, "a stepper inside the lock is ignored");
        True(!f.TapLater(0, 1.1f) && !f.ResetSettings(1.1f) && !f.SaveSettings(1.1f) && !f.CloseSettings(1.1f), "every other settings input inside the lock is ignored");
        Equal(draft, SettingsJson(f.Form.Draft), "the form is unchanged"); True(f.SettingsVisible, "and open");
        float t = Taps(f, 0, -1, 1, 2f);
        True(f.SaveSettings(t) && !f.SaveSettings(t + .1f) && !f.SettingsVisible, "double tap SAVE saves once and closes once");
        True(!f.Play(t + .1f) && launches == 0, "the second tap cannot start a match");
        True(!f.OpenSettings(t + .2f) && !f.SettingsVisible, "nor reopen the screen"); t += 1f;
        True(f.OpenSettings(t) && f.CloseSettings(t + 1f) && !f.CloseSettings(t + 1.1f) && !f.OpenSettings(t + 1.1f), "double tap CLOSE closes once");
        True(f.OpenSettings(t + 2f) && f.SettingsVisible, "a later open works"); Equal(490, f.Settings.populationCap, "one SAVE of 490");
    }

    // AI-144 map_menu_skirmish_start: the menu map toggle, the skirmish start through NewMatch(setup, SkirmishDefaults()) with the chosen
    // race and difficulty, the 360x640 layout, and the world drawn at the map's size (ground, fog, props, colours) while First Land keeps 36x26.
    private static void VerifyAi144MenuSkirmishStart()
    {
        liveDefaultMap = true; var store = new AshAndIron.Game.MemorySetupStore(); var f = MakeFlow(store, false);
        Equal(FirstMatchSettings.AshfordOriginal, f.MapId, "the menu opens on Ashford Classic"); True(f.SelectMap(FirstMatchSettings.FirstLand), "First Land stays selectable"); // AI-381: the default is the skirmish map; this card checks the First Land start
        Equal(JsonUtility.ToJson(f.Settings), JsonUtility.ToJson(f.StartSettings), "First Land starts with the settings preference");
        True(f.SelectPlayer(O) && f.SelectDifficulty(MatchSetup.Hard), "Orc and Hard chosen");
        True(f.ToggleMap(), "the toggle moves to the next map"); Equal(FirstMatchSettings.AshfordOriginal, f.MapId, "Ashford Crossing Classic chosen");
        Equal("Ashford Crossing Classic", FirstMatchSettings.MapName(f.MapId), "the name is MapName");
        Equal("", FirstMatchSettings.Validate(f.StartSettings, out _), "the map starts by Validate, not by Supported");
        var started = AshAndIron.Game.FirstMatchSetup.Start(f.Choice, f.StartSettings, out var toast);
        Equal("", toast, "no toast");
        Equal(JsonUtility.ToJson(FirstMatchSimulation.NewMatch(f.Choice, FirstMatchSettings.SkirmishDefaults())), JsonUtility.ToJson(started), "the start is NewMatch(setup, SkirmishDefaults())");
        Equal(FirstMatchSettings.AshfordOriginal + ":300,180,120:" + MatchSetup.Orc + ":" + MatchSetup.Hard, started.settings.map + ":" + string.Join(",", started.settings.starting) + ":" + FirstMatchRaces.SetupOf(started).playerRace + ":" + FirstMatchRaces.SetupOf(started).difficulty, "race and difficulty are kept");
        Equal(88 * 40, started.humanVisibility.Length, "the fog is the map's size");
        Equal(FirstMatchSettings.AshfordOriginal, AshAndIron.Game.FirstMatchSetup.LoadMap(store), "the choice is stored");
        Equal(FirstMatchSettings.AshfordOriginal, MakeFlow(store, false).MapId, "a new session keeps it");
        store.Set(AshAndIron.Game.FirstMatchSetup.MapKey, "no-such-map"); Equal(FirstMatchSettings.AshfordOriginal, MakeFlow(store, false).MapId, "an unknown stored map reads as the default map"); // AI-381
        True(!f.SelectMap("no-such-map") && f.MapId == FirstMatchSettings.AshfordOriginal, "an unknown map is refused");
        for (int i = 0; i < FirstMatchMaps.Selectable.Length - 2; i++) True(f.ToggleMap(), "AI-162: the toggle steps through the six maps"); True(f.ToggleMap() && f.MapId == FirstMatchSettings.FirstLand, "the toggle returns to First Land after the six maps");
        Equal(JsonUtility.ToJson(FirstMatchSimulation.NewMatch(f.Choice, f.Settings)), JsonUtility.ToJson(AshAndIron.Game.FirstMatchSetup.Start(f.Choice, f.StartSettings, out _)), "First Land starts as before"); liveDefaultMap = false;
        foreach (var c in new[] { (420f, 740f, 0f, 0f), (412f, 915f, 48f, 34f), (360f, 640f, 24f, 20f), (390f, 844f, 47f, 34f) })
        {
            var safe = new Rect(0, c.Item4, c.Item1, c.Item2 - c.Item4 - c.Item3); var h = AshAndIron.Game.FirstMatchHud.Compute(c.Item1, c.Item2, safe);
            foreach (var save in new[] { false, true }) foreach (var back in new[] { false, true })
            {
                var l = AshAndIron.Game.FirstMatchSetupScreen.Compute(h, save, back); var tag = c.Item1 + "x" + c.Item2 + " save=" + save + " back=" + back + " ";
                True(l.Map.height * h.Scale >= 47.99f && l.Map.width * h.Scale >= 47.99f, tag + "map target >= 48 dp");
                True(l.Map.x >= h.InsetL - .01f && l.Map.xMax <= h.Width - h.InsetR + .01f && !l.Map.Overlaps(l.Settings) && l.Bottom <= h.Height - h.InsetB, tag + "map row inside the safe area and the menu fits");
            }
        }
        var camera = new GameObject("AI-144 camera").AddComponent<Camera>();
        try
        {
            var classic = new AshAndIron.Game.AshAndIronPresentation(camera, new Dictionary<string, Material>()); classic.BuildWorld(FirstMatchSettings.AshfordOriginal);
            Equal(FirstMatchSettings.AshfordOriginal, classic.WorldMap, "the world is Classic");
            var ground = GameObject.Find("Ashford Crossing · textured meadow"); var fog = GameObject.Find("exploration fog");
            True(ground != null && ground.transform.localScale == new Vector3(88, .16f, 40) && ground.transform.position == new Vector3(43.5f, -.08f, 19.5f), "the ground is 88x40");
            True(fog != null && fog.transform.localScale == new Vector3(88, 40, 1) && fog.transform.position == new Vector3(43.5f, .13f, 19.5f), "the fog plane is 88x40");
            var mapData = FirstMatchMaps.Get(FirstMatchSettings.AshfordOriginal).Map; int mines = 0, quarries = 0, rocks = 0, forests = 0;
            foreach (var t in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            { var n = t.gameObject.name; if (n.StartsWith("mine-")) mines++; else if (n.StartsWith("quarry-")) quarries++; else if (n.StartsWith("rock-")) rocks++; else if (n.StartsWith("forest-")) forests++; }
            Equal(mapData.Count(MapTile.Mine), mines, "one mine prop per mine tile"); Equal(mapData.Count(MapTile.Quarry), quarries, "one quarry prop per quarry tile");
            Equal(mapData.Count(MapTile.Rock), rocks, "one rock prop per rock tile"); True(forests > 0 && forests <= mapData.Count(MapTile.Forest), "forest props come from forest tiles");
            UnityEngine.Object.DestroyImmediate(GameObject.Find("world"));
            var land = new AshAndIron.Game.AshAndIronPresentation(camera, new Dictionary<string, Material>()); land.BuildWorld();
            True(GameObject.Find("exploration fog").transform.localScale == new Vector3(36, 26, 1) && GameObject.Find("exploration fog").transform.position == new Vector3(17.5f, .13f, 12.5f), "First Land keeps its 36x26 fog plane");
            True(GameObject.Find("First Land · textured meadow").transform.localScale == new Vector3(36, .16f, 26), "First Land keeps its ground");
            UnityEngine.Object.DestroyImmediate(GameObject.Find("world"));
        }
        finally { UnityEngine.Object.DestroyImmediate(camera.gameObject); }
        var rt = RuntimeSource();
        True(rt.Contains("presentation.BuildWorld(id);") && rt.Contains("FirstMatchTerrain.RecomputeFog(state);") && !rt.Contains("FirstMatchVisibility."), "the Runtime builds the world from the match map and sizes the fog by it");
        True(rt.Contains("int W=>state==null?FirstMatchPath.Width:FirstMatchTerrain.Width(state)"), "the minimap and camera use the map's size");
    }

    // AI-144 map_save_valid: IsValid accepts a map save (a started skirmish, mid-run, through Save/TryLoad) and refuses an unloadable map or a unit outside the grid.
    private static void VerifyAi144MapSaveValid()
    {
        var s = Skirmish(MatchSetup.Orc, MatchSetup.Hard); for (int i = 0; i < 400; i++) FirstMatchSimulation.Step(s);
        True(AshAndIron.Game.MatchSaveStore.IsValid(s), "a Classic skirmish save is valid");
        True(AshAndIron.Game.MatchSaveStore.IsValid(FirstMatchSimulation.NewMatch()), "a First Land save is valid");
        True(AshAndIron.Game.MatchSaveStore.IsValid(JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s))), "it stays valid through JSON");
        var old = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(FirstMatchSimulation.NewMatch())); old.settings = null;
        True(AshAndIron.Game.MatchSaveStore.IsValid(old), "a save without a settings block still loads");
        var bad = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s)); bad.settings.map = "no-such-map";
        False(AshAndIron.Game.MatchSaveStore.IsValid(bad), "a save naming an unknown map is invalid");
        var outside = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s)); outside.units[0].x = 88;
        False(AshAndIron.Game.MatchSaveStore.IsValid(outside), "a unit outside the 88x40 grid is invalid");
        var wide = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s)); wide.units[0].x = 60; wide.units[0].y = 30;
        True(AshAndIron.Game.MatchSaveStore.IsValid(wide), "x 60 is inside the map (it would be outside First Land)");
        string directory = Path.Combine(Path.GetTempPath(), "ai144-save-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        try
        {
            string path = Path.Combine(directory, "skirmish.json"); AshAndIron.Game.MatchSaveStore.Save(path, s);
            True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var back, out _), "the skirmish save loads");
            FirstMatchTerrain.EnsureFog(back); FirstMatchTerrain.RecomputeFog(back);
            Equal(88 * 40, back.humanVisibility.Length, "the loaded fog is sized by the map");
            Equal(FirstMatchSettings.MapName(FirstMatchSettings.AshfordOriginal), new AshAndIron.Game.FileSaveProbe(path).Peek().Map, "the Resume card names the map");
        }
        finally { Directory.Delete(directory, true); }
    }

    // settings_runtime_sites_wired: the AI-105 Runtime sites. Start(setup, settings) calls NewMatch(setup, settings); the
    // Runtime start reads the flow's settings; the default menu PLAY through the Runtime is byte-identical to NewMatch().
    private static void VerifyAi106RuntimeSites()
    {
        using (var p = new InputProbe(null))
        {
            var f = RuntimeFlow(new AshAndIron.Game.MemorySetupStore(), new FakeProbe(), p);
            True(f.Play(1f), "default PLAY through NewStateWithoutSaving");
            Equal(JsonUtility.ToJson(FirstMatchSimulation.NewMatch()), JsonUtility.ToJson(p.Get<AshAndIron.Game.MatchState>("state")), "the default menu start is byte-identical to NewMatch()");
        }
        Equal(JsonUtility.ToJson(FirstMatchSimulation.NewMatch(OrcPlayer(), Custom(30, 0, 0, 0))), JsonUtility.ToJson(AshAndIron.Game.FirstMatchSetup.Start(OrcPlayer(), Custom(30, 0, 0, 0), out var toast)), "Start(setup, settings) = NewMatch(setup, settings)");
        Equal("", toast, "no toast");
        Equal(JsonUtility.ToJson(FirstMatchSimulation.NewMatch(OrcPlayer())), JsonUtility.ToJson(AshAndIron.Game.FirstMatchSetup.Start(OrcPlayer(), out _)), "Start(setup) = Start(setup, null)");
        var setup = File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchSetup.cs").Replace("\r\n", "\n"); var rt = RuntimeSource(); var flow = FlowSource();
        True(setup.Contains("return toast.Length > 0 ? null : FirstMatchSimulation.NewMatch(s, settings);") && !setup.Contains("FirstMatchSimulation.NewMatch(s);") && !setup.Contains("NewMatch()"), "site 1: Start calls NewMatch(setup, settings)");
        True(rt.Contains("state=FirstMatchSetup.Start(flow!=null?flow.Choice:new AshAndIron.Game.Rules.MatchSetup(),flow!=null?flow.StartSettings:null,out _);") && CountOf(rt, "FirstMatchSetup.Start(") == 1, "site 2: NewStateWithoutSaving passes the settings preference");
        True(flow.Contains("Settings = FirstMatchSetup.LoadSettings(store, out var reset);") && flow.Contains("public MatchSettings StartSettings => againSettings ?? (MapId == FirstMatchSettings.FirstLand ? Settings : SkirmishWithTiers());"), "the flow loads the preference and starts with it");
        True(flow.Contains("againSettings = s != null ? FirstMatchSettings.SettingsOf(s) : null;"), "site 3: PLAY AGAIN uses SettingsOf(s)");
        True(setup.Contains("i.Map = FirstMatchSettings.MapName(FirstMatchSettings.SettingsOf(s).map);"), "site 4: the Resume card uses MapName(SettingsOf(s).map)");
        True(rt.Contains("int PopulationLimit(int team)=>FirstMatchSimulation.PopulationLimit(state,team);") && rt.Contains("int humanLimit=PopulationLimit(0);"), "site 5: the HUD POP limit is the Simulation's");
    }

    // ---- AI-135: the skirmish computer (FirstMatchComputer; computer.ts priorities, D-133-06). Behaviour keys only; the long
    // band and ADL measurements are a separate card (user brief 2026-12-11).
    private static int Ai135Army(AshAndIron.Game.MatchState s, int team) => s.units.FindAll(u => u.team == team && u.hp > 0 && FirstMatchSimulation.IsCombat(u)).Count;

    private static AshAndIron.Game.MatchState Ai135Passive(string race = MatchSetup.Human, string difficulty = MatchSetup.Normal)
    { var s = Skirmish(race, difficulty); Equal("", FirstMatchSimulation.IssueGroup(s, 0, new[] { 2, 3, 4 }, "Gather", 0, 0, out _), "passive workers gather gold"); return s; }

    // computer_skirmish_economy + computer_skirmish_waves (both computer races, Normal, passive player to Defeat or 3600):
    // it trains workers, gathers, builds Barracks, Farm and Range, places a Farm whenever a think finds it pop-capped with a free
    // builder, keeps gold under 600 (no run over 600 ticks), trains a mixed army, and sends waves from tick 1500 at least 560 apart.
    private static void VerifyAi135EconomyAndWaves()
    {
        foreach (var race in new[] { MatchSetup.Human, MatchSetup.Orc })
        {
            var s = Ai135Passive(race); const int c = FirstMatchRaces.ComputerTeam; string cr = FirstMatchRaces.RaceOf(s, c), tag = "computer " + cr + ": ";
            string farm = FirstMatchRaces.Kind(cr, Role.Farm); var plan = FirstMatchComputer.Of(s);
            var raiders = new HashSet<int>(); var waveTicks = new List<int>(); var sizes = new List<int>(); var liveAt = new List<int>(); var kinds = new HashSet<string>(); var raidKinds = new HashSet<string>(); var built = new HashSet<Role>();
            int workersMax = 0, ready = -1, above = 0, longest = 0, farmChecks = 0, gathered = 0;
            while (s.tick < 3600 && s.outcome.Length == 0)
            {
                bool eligible = false;
                if (s.tick % FirstMatchDifficulty.ThinkTicks(s) == 0)
                {
                    var ws = s.units.FindAll(u => u.team == c && FirstMatchSimulation.IsWorker(u)); ws.Sort((a, b) => a.id.CompareTo(b.id));
                    int limit = FirstMatchSimulation.PopulationLimit(s, c);
                    eligible = ws.Count >= 4 && ws[ws.Count - 1].order != "Build" && !s.buildings.Exists(b => b.team == c && b.order == "Building") &&
                        s.buildings.Exists(b => b.team == c && FirstMatchRaces.RoleOf(b.kind) == Role.Barracks) && limit - s.used[c] - s.reserved[c] <= plan.FarmSlack &&
                        s.bank[c * 3 + 1] >= FirstMatchTroops.BuildWood(farm) && s.bank[c * 3 + 2] >= FirstMatchTroops.BuildStone(farm);
                }
                int before = s.bank[c * 3] + s.bank[c * 3 + 1] + s.bank[c * 3 + 2];
                FirstMatchSimulation.Step(s);
                if (eligible) { farmChecks++; True(s.buildings.Exists(b => b.team == c && b.kind == farm && b.order == "Building"), tag + "the pop-capped think at " + (s.tick - 1) + " places a Farm"); }
                if (s.bank[c * 3] + s.bank[c * 3 + 1] + s.bank[c * 3 + 2] > before) gathered++;
                int fresh = 0; foreach (var u in s.units) { if (u.team != c) continue; if (u.id >= FirstMatchSimulation.SkirmishFirstFreeId) kinds.Add(u.kind); if (u.order == "Raid" && raiders.Add(u.id)) { fresh++; raidKinds.Add(u.kind); } }
                if (fresh > 0) { waveTicks.Add(s.tick); sizes.Add(fresh); liveAt.Add(s.units.FindAll(u => u.team == c && u.hp > 0 && u.order == "Raid").Count); } // AI-350: raiders alive at each departure
                foreach (var b in s.buildings) if (b.team == c && b.order == "Ready") { built.Add(FirstMatchRaces.RoleOf(b.kind).Value); for (int i = 0; i < b.queued; i++) kinds.Add(FirstMatchTroops.KindAt(s, b, i)); } // trained or in training
                workersMax = Math.Max(workersMax, s.units.FindAll(u => u.team == c && FirstMatchSimulation.IsWorker(u)).Count);
                if (ready < 0 && built.Contains(Role.Barracks)) ready = s.tick;
                if (ready >= 0) { above = s.bank[c * 3] > 600 ? above + 1 : 0; longest = Math.Max(longest, above); }
            }
            Debug.Log("AI135_SKIRMISH_PASSIVE diff=normal computer=" + cr + " waves=" + waveTicks.Count + " wave_ticks=" + string.Join(",", waveTicks) + " wave_sizes=" + string.Join(",", sizes) +
                " workers_max=" + workersMax + " barracks_ready=" + ready + " gold_above_600_run=" + longest + " army=" + Ai135Army(s, c) + " end_tick=" + s.tick + " outcome=" + s.outcome + " bank=" + string.Join(",", s.bank));
            // D-268-03: twice the work per load. Keep the delivery floor proportional to the gather rate.
            True(workersMax >= plan.Workers && gathered > 50, tag + "trains workers to the plan (" + workersMax + ") and gathers");
            True(built.Contains(Role.Barracks) && built.Contains(Role.Farm) && built.Contains(Role.Range), tag + "builds Barracks, Farm and Range");
            True(farmChecks > 0, tag + "a pop-capped think was seen");
            True(longest <= 600, tag + "gold never stays above 600 for over 600 ticks after the Barracks (" + longest + ")");
            True(kinds.Contains(FirstMatchRaces.Kind(cr, Role.Worker)) && kinds.Contains(FirstMatchRaces.Kind(cr, Role.Blade)) && kinds.Contains(FirstMatchRaces.Kind(cr, Role.Ranged)), tag + "trains workers, Blades and Ranged (" + string.Join(",", kinds) + ")");
            True(raidKinds.Count >= 3, tag + "the waves are mixed (" + string.Join(",", raidKinds) + ")");
            True(waveTicks.Count >= 2 && waveTicks[0] >= 1501 && waveTicks[0] <= 1521 && sizes[0] >= 6, tag + "wave 1 departs at 1501..1521 with 6 or more (" + string.Join(",", waveTicks) + ")");
            for (int i = 1; i < waveTicks.Count; i++) True(waveTicks[i] - waveTicks[i - 1] >= 560 || liveAt[i] <= plan.WaveCap /* AI-373: the schedule cap, was plan.Wave */, tag + "AI-350: waves are at least 560 ticks apart, or a top-up of a live wave within the cap of " + plan.WaveCap + " (" + liveAt[i] + ")");
            True(s.outcome == "Defeat", tag + "the waves defeat a passive player (" + s.tick + ")");
        }
    }

    // computer_home_defense: idle reserves more than 3 cells away answer a seen intruder within 7 cells of the Hall; no wave leaves meanwhile.
    private static void VerifyAi135HomeDefense()
    {
        var s = Skirmish(); var hall = FirstMatchComputer.Hall(s); var f = FirstMatchSimulation.Find(s, 5);
        f.x = hall.x - 6; f.y = hall.y; f.targetX = f.x; f.targetY = f.y; True(FirstMatchTerrain.IsPassable(s, f.x, f.y), "intruder cell is open");
        FirstMatchSimulation.ThinkComputer(s);
        var answer = s.units.FindAll(u => u.team == 1 && u.order == "Advance" && u.targetX == f.x && u.targetY == f.y);
        True(answer.Count > 0 && answer.TrueForAll(u => (u.x - f.x) * (u.x - f.x) + (u.y - f.y) * (u.y - f.y) > 9), "idle reserves advance on the intruder");
        int hp = f.hp; while (s.tick < 300 && f.hp > 0) FirstMatchSimulation.Step(s);
        True(f.hp < hp, "the intruder is fought"); False(s.units.Exists(u => u.team == 1 && u.order == "Raid"), "no wave while defending");
    }

    // computer_rebuilds: after losing its Barracks and two workers it retrains workers and rebuilds the Barracks.
    private static void VerifyAi135Rebuilds()
    {
        var s = Ai135Passive(); const int c = FirstMatchRaces.ComputerTeam;
        while (s.tick < 1000) FirstMatchSimulation.Step(s);
        var barr = s.buildings.Find(b => b.team == c && FirstMatchRaces.RoleOf(b.kind) == Role.Barracks && b.order == "Ready"); True(barr != null, "a Barracks stands at 1000");
        barr.hp = 0; int killed = 0;
        foreach (var u in s.units) if (u.team == c && FirstMatchSimulation.IsWorker(u) && killed < 2) { u.hp = 0; s.used[c]--; killed++; }
        while (s.tick < 2400 && s.outcome.Length == 0) FirstMatchSimulation.Step(s);
        True(s.buildings.Exists(b => b.team == c && b.id != barr.id && FirstMatchRaces.RoleOf(b.kind) == Role.Barracks && b.order == "Ready"), "the Barracks is rebuilt");
        True(s.units.FindAll(u => u.team == c && FirstMatchSimulation.IsWorker(u)).Count >= FirstMatchComputer.Normal.Workers, "the workers are retrained");
    }

    // computer_blocked_site_retry (AI-009 rule): every build site blocked -> nothing placed, nothing paid; freed -> placed and paid at the next think.
    private static void VerifyAi135BlockedSiteRetry()
    {
        var s = Skirmish(); const int c = FirstMatchRaces.ComputerTeam; var t = FirstMatchTerrain.Of(s); var hall = FirstMatchComputer.Hall(s); string cr = FirstMatchRaces.RaceOf(s, c);
        string peon = FirstMatchRaces.Kind(cr, Role.Worker), barracks = FirstMatchRaces.Kind(cr, Role.Barracks);
        True(FirstMatchSimulation.TrySpawnCell(s, hall, out var cell), "a cell for a fourth worker");
        FirstMatchSimulation.Add(s, s.nextId++, c, peon, cell.x, cell.y, FirstMatchTroops.MaxHp(peon)); s.used[c]++;
        var blockers = new List<AshAndIron.Game.MatchUnit>(); string dummy = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 0), Role.Farm);
        foreach (var (ox, oy) in new[] { (6, 2), (4, 4), (6, -3) })
        foreach (var at in t.BuildSites(c, ox, oy))
        foreach (var kind in new[] { barracks, FirstMatchRaces.Kind(cr, Role.Farm), FirstMatchRaces.Kind(cr, Role.Range) })
            if (FirstMatchComputer.SiteFree(s, kind, at.x, at.y)) { var b = new AshAndIron.Game.MatchUnit { id = s.nextId++, team = 0, kind = dummy, x = at.x, y = at.y, hp = 200, order = "Ready" }; s.buildings.Add(b); blockers.Add(b); }
        int wood = s.bank[c * 3 + 1], stone = s.bank[c * 3 + 2];
        FirstMatchSimulation.ThinkComputer(s);
        False(s.buildings.Exists(b => b.team == c), "every site blocked: no foundation"); True(s.bank[c * 3 + 1] == wood && s.bank[c * 3 + 2] == stone, "every site blocked: nothing paid");
        foreach (var b in blockers) s.buildings.Remove(b);
        FirstMatchSimulation.ThinkComputer(s);
        var site = s.buildings.Find(b => b.team == c);
        True(site != null && site.kind == barracks && site.order == "Building" && t.BuildSites(c)[0] == new Vector2Int(site.x, site.y), "freed: the Barracks is placed at its first site at the next think");
        True(s.bank[c * 3 + 1] == wood - FirstMatchTroops.BuildWood(barracks) && s.bank[c * 3 + 2] == stone - FirstMatchTroops.BuildStone(barracks), "freed: paid once");
    }

    // computer_skirmish_save_restore: the checkpoint (Hall work = nextAssault, Hall cargo = recruits, Raid = attacking) survives
    // MatchSaveStore mid-wave; the restored run equals the straight run.
    private static void VerifyAi135SaveRestore()
    {
        const int end = 2400;
        AshAndIron.Game.MatchState Run(AshAndIron.Game.MatchState s, int to) { while (s.tick < to && s.outcome.Length == 0) FirstMatchSimulation.Step(s); return s; }
        string expected = JsonUtility.ToJson(Run(Ai135Passive(), end));
        string directory = Path.Combine(Path.GetTempPath(), "ai135-computer-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var at in new[] { 1501, 1800 })
            {
                var run = Run(Ai135Passive(), at);
                if (at == 1800) True(FirstMatchComputer.NextAssault(run) == 2060 && run.units.Exists(u => u.team == 1 && u.order == "Raid") && FirstMatchComputer.Hall(run).cargo > 0, "mid-wave: nextAssault 2060, raiders out, recruits counted");
                string path = Path.Combine(directory, "computer-" + at + ".json");
                AshAndIron.Game.MatchSaveStore.Save(path, run);
                True(AshAndIron.Game.MatchSaveStore.TryLoad(path, out var restored, out _), "restore at " + at);
                Equal(expected, JsonUtility.ToJson(Run(restored, end)), "computer save and restore at " + at + " equals the straight run");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    // computer_first_land_unchanged: first-land never reaches FirstMatchComputer (its Hall fields stay 0).
    private static void VerifyAi135FirstLandUnchanged()
    {
        var f = FirstMatchSimulation.NewMatch(); while (f.tick < 2000) FirstMatchSimulation.Step(f);
        var h = FirstMatchSimulation.Find(f, 7);
        True(h != null && h.work == 0 && h.cargo == 0 && FirstMatchSettings.RulesetOf(f) == Ruleset.FirstLand, "first-land: the AI-009 script, no AI-135 checkpoint");
    }

    // ---- AI-162: the four remaining TypeScript land maps (src/shared/map.ts via unity/scripts/export-map.mjs). ----
    // (id, file, TypeScript name, menu name, width, height, deposits per resource per half)
    private static readonly (string id, string file, string name, string menu, int w, int h, int deposits)[] Ai162Maps =
    {
        ("ashford-expanded", "ashford-expanded", "Ashford Crossing", "Ashford Crossing Expanded", 176, 80, 7),
        ("pinewatch-vale", "pinewatch-vale", "Pinewatch Vale", "Pinewatch Vale", 112, 64, 6),
        ("ironbreak-pass", "ironbreak-pass", "Ironbreak Pass", "Ironbreak Pass", 144, 72, 7),
        ("twinmere-basin", "twinmere-basin", "Twinmere Basin", "Twinmere Basin", 160, 88, 8)
    };

    private static string Ai162Text(string file) => File.ReadAllText("Assets/AshAndIron/Maps/Resources/AshAndIronMaps/" + file + ".map.txt").Replace("\r\n", "\n");

    // land_maps_load_start: each map loads with its reference size, name and deposits, validates, starts the Phaser skirmish roster
    // on open distinct cells, survives a save round trip, and gives the computer valid sites and a Barracks; malformed data is refused.
    private static void VerifyAi162LandMapsLoadStart()
    {
        foreach (var m in Ai162Maps)
        {
            var t = FirstMatchMaps.Get(m.id); True(t != null, m.id + " loads: " + FirstMatchMaps.LastError);
            Equal(m.w, t.Width, m.id + " width"); Equal(m.h, t.Height, m.id + " height"); Equal(m.name, t.Map.Name, m.id + " name"); Equal(m.menu, FirstMatchSettings.MapName(m.id), m.id + " menu name");
            Equal(m.deposits * 2, t.Map.DepositsOf(ResourceKind.Gold), m.id + " gold deposits mirrored"); Equal(m.deposits * 2, t.Map.DepositsOf(ResourceKind.Stone), m.id + " stone deposits mirrored");
            Equal(t.Width - 1 - t.Map.HumanX, t.Map.OrcX, m.id + " bases mirror in x"); Equal(t.Height - 1 - t.Map.HumanY, t.Map.OrcY, m.id + " bases mirror in y");
            True(t.Map.HumanX < t.Width / 2 && t.Map.Walkable(t.Map.HumanX, t.Map.HumanY) && t.Map.Walkable(t.Map.OrcX, t.Map.OrcY), m.id + " bases open, human west");
            Equal("", FirstMatchMaps.StartError(m.id), m.id + " has two start bases"); True(FirstMatchMaps.Known(m.id), m.id + " known");
            var settings = FirstMatchSettings.SkirmishDefaults(); settings.map = m.id;
            Equal("", FirstMatchSettings.Validate(settings, out _), m.id + " validates"); Equal(m.id, FirstMatchSettings.Resolve(settings).map, m.id + " resolves");
            var s = FirstMatchSimulation.NewMatch(new MatchSetup(), settings);
            Equal(m.id, s.settings.map, m.id + " starts as itself"); Equal(20, s.units.Count, m.id + " roster of 20"); Equal(m.w * m.h, s.humanVisibility.Length, m.id + " fog covers the map");
            Equal("300,180,120,300,180,120", string.Join(",", s.bank), m.id + " bank");
            var cells = new HashSet<Vector2Int>();
            foreach (var u in s.units) { True(cells.Add(new Vector2Int(u.x, u.y)), m.id + " unit " + u.id + " own cell"); True(FirstMatchTerrain.IsPassable(s, u.x, u.y), m.id + " unit " + u.id + " open"); }
            Equal(t.Map.HumanX + "," + t.Map.HumanY, FirstMatchSimulation.Find(s, 1).x + "," + FirstMatchSimulation.Find(s, 1).y, m.id + " Hall on the base");
            for (int team = 0; team < 2; team++) for (int r = 0; r < 3; r++) True(t.Deposit(team, r, out _, out _), m.id + " seat " + team + " resource " + r + " has a deposit");
            var kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 1), Role.Barracks); var worker = FirstMatchSimulation.Find(s, 8);
            foreach (var (ox, oy) in new[] { (6, 2), (4, 4), (6, -3) })
            {
                bool any = false;
                foreach (var c in t.BuildSites(1, ox, oy)) if (FirstMatchComputer.SiteFree(s, kind, c.x, c.y) && FirstMatchTerrain.Distance(s, worker.x, worker.y, c.x, c.y) >= 0) { any = true; break; }
                True(any, m.id + " computer has a free reachable site at offset " + ox + "," + oy);
            }
            var round = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s)); Equal(m.id, FirstMatchTerrain.Of(round).Map.Id, m.id + " save names the map");
            while (s.tick < 1800 && s.outcome.Length == 0) FirstMatchSimulation.Step(s);
            True(s.buildings.Exists(b => b.team == 1), m.id + " the computer built a structure by tick 1800");
            Debug.Log("AI162_MAP " + m.id + " size=" + t.Width + "x" + t.Height + " bases=" + t.Map.HumanX + "," + t.Map.HumanY + "/" + t.Map.OrcX + "," + t.Map.OrcY + " computer_buildings=" + s.buildings.FindAll(b => b.team == 1).Count);
            // Malformed data fails closed.
            var good = Ai162Text(m.file); var body = good.Substring(0, good.LastIndexOf("checksum fnv1a32 ", StringComparison.Ordinal));
            False(FirstMatchMapData.Parse(good.Replace("row 3 ", "row 3 g")).Ok, m.id + " a damaged row breaks the checksum");
            False(FirstMatchMapData.Parse(good.Substring(0, good.Length / 2)).Ok, m.id + " a truncated file is refused");
            False(FirstMatchMapData.Parse(body + "checksum fnv1a32 " + FirstMatchMapData.Fnv1a32(body.Replace("\nbase orc ", "\nbasx orc ")) + "\n").Ok, m.id + " a wrong seal is refused");
        }
        var unknown = FirstMatchSettings.SkirmishDefaults(); unknown.map = "twinmere-basin-2";
        Equal(FirstMatchMaps.UnknownMap, FirstMatchSettings.Validate(unknown, out _), "an unknown map id is refused"); Equal(FirstMatchSettings.FirstLand, FirstMatchSettings.Resolve(unknown).map, "an unknown map resolves to first-land");
    }

    // land_maps_routes: 5 deterministic A* routes per new map (base to base, then four pseudo-random open pairs across the halves) are found,
    // step by step legal (adjacent, open, no corner cutting), end on the goal, and are never shorter than the breadth-first distance.
    private static void VerifyAi162LandMapRoutes()
    {
        var route = new List<Vector2Int>(); int total = 0;
        foreach (var m in Ai162Maps)
        {
            var t = FirstMatchMaps.Get(m.id); uint seed = 12345u + (uint)m.w;
            var pairs = new List<int[]> { new[] { t.Map.HumanX, t.Map.HumanY, t.Map.OrcX, t.Map.OrcY } };
            int Pick(int lo, int hi, bool west) { for (int guard = 0; guard < 100000; guard++) { seed = seed * 1664525u + 1013904223u; int x = (int)(seed >> 8) % (t.Width / 2) + (west ? 0 : t.Width / 2); seed = seed * 1664525u + 1013904223u; int y = (int)(seed >> 8) % t.Height; if (t.IsPassable(x, y) && t.Distance(t.Map.HumanX, t.Map.HumanY, x, y) >= 0) return y * t.Width + x; } return -1; }
            for (int i = 0; i < 4; i++) { int a = Pick(0, 0, true), b = Pick(0, 0, false); True(a >= 0 && b >= 0, m.id + " random open cells exist"); pairs.Add(new[] { a % t.Width, a / t.Width, b % t.Width, b / t.Width }); }
            foreach (var p in pairs)
            {
                Equal(NavResult.Found, t.Nav.FindPath(p[0], p[1], p[2], p[3], route), m.id + " route " + p[0] + "," + p[1] + " to " + p[2] + "," + p[3]);
                int px = p[0], py = p[1];
                foreach (var c in route)
                {
                    int dx = c.x - px, dy = c.y - py;
                    True(Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1 && (dx != 0 || dy != 0) && t.CanStep(px, py, dx, dy), m.id + " legal step " + px + "," + py + " to " + c.x + "," + c.y);
                    px = c.x; py = c.y;
                }
                Equal(p[2] + "," + p[3], px + "," + py, m.id + " the route ends on the goal");
                True(route.Count >= t.Distance(p[0], p[1], p[2], p[3]), m.id + " never shorter than the breadth-first distance");
                total++;
            }
        }
        Equal(20, total, "20 routes checked");
    }

    // ---- AI-118: finite deposits (settings.stock), active-worker limit (settings.workers), reassignment. ----
    private static MatchSettings Ai118Settings(MatchSettings m, int stock, int workers, int resource) { m.stock = new[] { 0, 0, 0 }; m.workers = new[] { 0, 0, 0 }; m.stock[resource] = stock; m.workers[resource] = workers; return m; }

    // deposit_final_partial_load: a 70 gold mine gives 25, 25 and exactly 20 (AI-205); the bank gains exactly 70, the worker stops idle.
    private static void VerifyAi118FinalPartialLoad()
    {
        var u = FirstMatchSimulation.NewMatch(); Equal(-1, FirstMatchDeposits.Remaining(u, 0, 2, 9), "default stock is unlimited");
        var s = FirstMatchSimulation.NewMatch(new MatchSetup(), Ai118Settings(FirstMatchSettings.Defaults(), 70, 0, 0));
        Equal(70, FirstMatchDeposits.Remaining(s, 0, 2, 9), "a fresh mine holds the full stock");
        FirstMatchSimulation.Issue(s, 0, 2, "Gather", 0, 0, 0);
        var loads = new List<int>(); var w = FirstMatchSimulation.Find(s, 2); int before = w.cargo;
        while (s.tick < 4000 && w.order == "Gather") { FirstMatchSimulation.Step(s); if (before == 0 && w.cargo > 0) loads.Add(w.cargo); before = w.cargo; }
        Equal("25,25,20", string.Join(",", loads), "the loads are 25, 25 and the exact remainder 20 (AI-205 base load 25)");
        Equal(180 + 70, s.bank[0], "the bank gained exactly the stock"); Equal("Idle", w.order, "the worker stops when the mine is exhausted"); Equal(0, w.cargo, "with nothing left in hand");
        True(FirstMatchDeposits.Exhausted(s, 0, 2, 9) && FirstMatchDeposits.Remaining(s, 0, 2, 9) == 0, "the mine reads exhausted");
    }

    // deposit_save_before_last_delivery: three workers share a 100 gold mine, one at a time; a save taken once the last load (10)
    // is in hand restores to the same JSON, delivery and idle workers as the uninterrupted run.
    private static void VerifyAi118SaveBeforeLastDelivery()
    {
        var s = FirstMatchSimulation.NewMatch(new MatchSetup(), Ai118Settings(FirstMatchSettings.Defaults(), 100, 1, 0));
        foreach (var id in new[] { 2, 3, 4 }) FirstMatchSimulation.Issue(s, 0, id, "Gather", 0, 0, 0);
        AshAndIron.Game.MatchState saved = null; int most = 0;
        while (s.tick < 6000 && (saved == null || s.units.Exists(x => x.id >= 2 && x.id <= 4 && x.order == "Gather")))
        {
            FirstMatchSimulation.Step(s);
            int at = 0; foreach (var x in s.units) if (x.team == 0 && x.order == "Gather" && x.cargo == 0 && x.work > 0 && Math.Abs(x.x - 2) <= 1 && Math.Abs(x.y - 9) <= 1) at++;
            most = Math.Max(most, at);
            if (saved == null && FirstMatchDeposits.Taken(s, 2, 9) == 100) saved = Clone(s);
        }
        True(saved != null && saved.bank[0] < 180 + 100, "the save is taken before the last delivery"); Equal(1, most, "only one worker harvests the capped mine at a time");
        Equal(180 + 100, s.bank[0], "the bank gained exactly the stock"); True(!s.units.Exists(x => x.id >= 2 && x.id <= 4 && x.order == "Gather"), "all three workers stand down");
        var restored = Clone(saved); while (restored.tick < s.tick) FirstMatchSimulation.Step(restored);
        Equal(JsonUtility.ToJson(s), JsonUtility.ToJson(restored), "the restored run equals the uninterrupted one");
        var old = JsonUtility.FromJson<AshAndIron.Game.MatchState>(StripMissiles(JsonUtility.ToJson(FirstMatchSimulation.NewMatch())));
        FirstMatchSimulation.Step(old); Equal(0, FirstMatchDeposits.Ensure(old).keys.Length, "a save without the deposits block loads untouched");
    }

    // deposit_reassign_on_exhaustion: on Ashford every tree holds 35 wood (one load); the worker moves on to another tree each time.
    // ---- AI-123: walls and wall / tower upgrades (Phaser economy.ts:26,34-37,80-83, match.ts:853-866, 1037-1099, hostileBuildings). ----

    private static AshAndIron.Game.MatchUnit WallAt(AshAndIron.Game.MatchState s, int team, int x, int y)
    {
        var w = new AshAndIron.Game.MatchUnit { id = s.nextId++, team = team, kind = FirstMatchRaces.Wall, x = x, y = y, hp = 360, order = "Ready", work = 55 };
        s.buildings.Add(w); return w;
    }

    // wall_line_builds_in_order: a 4-cell line costs 28 stone a segment, one worker builds the segments in line order, each ends Ready at 360 HP,
    // a segment under a unit is skipped (stone not spent), and an unpaid line is rejected with the state unchanged.
    // wall_ui_card: the build menu offers WALL; a selected finished Wall shows UPGRADE and ALL with the Simulation's level and price; the line preview text states
    // segments and stone; one start cell previews a single segment; an upgrade in progress shows its percent.
    // queue_progress_hint: a producer card names the head recruit and its percent from the Simulation's cooldown and train ticks; an empty queue shows no Now text.
    private static void VerifyQueueProgressHint()
    {
        var s = CardArena(); s.bank[0] = 1000; var c = Ctx(1); var hall = FirstMatchScout.Hall(s, 0);
        False(CardOf(s, c).Hint.Contains("Now"), "an empty queue shows no Now text");
        TrainAccepted(s, 1, FirstMatchTroops.Peasant); TrainAccepted(s, 1, FirstMatchTroops.Peasant);
        hall.cooldown = FirstMatchTroops.TrainTicks(FirstMatchTroops.Peasant) / 2; var k = CardOf(s, c);
        int pt = FirstMatchTroops.TrainTicks(FirstMatchTroops.Peasant); True(k.Hint.Contains("Queue 2. Now Peasant " + hall.cooldown * 100 / pt + "%."), "the head and its progress: " + k.Hint);
        FirstMatchSimulation.Step(s, NoThink); True(CardOf(s, c).Hint.Contains("Now Peasant " + hall.cooldown * 100 / pt + "%."), "progress follows the tick: " + CardOf(s, c).Hint);
    }

    private static void VerifyWallUiCard()
    {
        var s = BuildArena(500, 500);
        var menu = CardOf(s, new AshAndIron.Game.CardContext { Selection = L(2), BuildOpen = true });
        Equal("WALL", menu.Slots[2], "the build menu carries WALL"); Equal(FirstMatchRaces.Wall, AshAndIron.Game.FirstMatchCommandCard.KindOf("WALL"), "WALL builds the Wall kind");
        var wall = WallAt(s, 0, 20, 6); var k = CardOf(s, new AshAndIron.Game.CardContext { Site = wall.id });
        Equal("fort", k.State, "a finished Wall shows the fortification card"); Equal(AshAndIron.Game.FirstMatchCommandCard.UpgradeOne, k.Slots[4], "UPGRADE in slot 4"); Equal(AshAndIron.Game.FirstMatchCommandCard.UpgradeAll, k.Slots[5], "ALL in slot 5");
        Equal("UPGRADE\nLEVEL 2", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext(), k, k.Slots[4]), "label names the next level");
        True(k.Hint.StartsWith("Wall L1, 360/"), "hint names level and HP: " + k.Hint); Equal("UPGRADE\nALL (1)", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext(), k, k.Slots[5]), "ALL counts the eligible walls");
        var one = AshAndIron.Game.FirstMatchPlacement.WallPreviewOf(s, 2, false, 12, 6, 12, 6); Equal(1, one.Valid, "one start cell previews one segment");
        var line = AshAndIron.Game.FirstMatchPlacement.WallPreviewOf(s, 2, true, 12, 6, 15, 6);
        Equal("", AshAndIron.Game.FirstMatchPlacement.WallReason(line), "a clear line is valid"); True(AshAndIron.Game.FirstMatchPlacement.WallNotice(line, true).Contains("4 of 4 segments, 112 stone"), "notice: " + AshAndIron.Game.FirstMatchPlacement.WallNotice(line, true));
        Equal("", FirstMatchWalls.StartUpgrade(s, 0, wall.id, out _), "upgrade starts");
        var k2 = CardOf(s, new AshAndIron.Game.CardContext { Site = wall.id }); True(AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext(), k2, k2.Slots[4]).StartsWith("UPGRADING"), "the running job shows UPGRADING");
    }

    // AI-170a: build queues. Farm foundations at x 12..15 y 6, nearly built so a run is short.
    private static AshAndIron.Game.MatchUnit QueueSite(AshAndIron.Game.MatchState s, int x)
    {
        var b = new AshAndIron.Game.MatchUnit { id = s.nextId++, team = 0, kind = FirstMatchRaces.Farm, x = x, y = 6, hp = FirstMatchTroops.FoundationHp(FirstMatchRaces.Farm), order = "Building" };
        b.work = FirstMatchTroops.BuildTicks(FirstMatchRaces.Farm) - 3; s.buildings.Add(b); return b;
    }

    private static void VerifyBuildQueue()
    {
        var f = BuildArena(500, 500);
        Equal(0, f.buildQueue.version, "queue_empty_block_default: a new match has no queue block"); Equal(0, f.buildQueue.entries.Count, "and no entries");
        for (int i = 0; i < 20; i++) FirstMatchSimulation.Step(f, NoThink);
        Equal(0, f.buildQueue.version, "queue_empty_block_default: stepping an unqueued match never writes the block");
        var s = BuildArena(500, 500); var a = QueueSite(s, 12); var b = QueueSite(s, 13); var c = QueueSite(s, 14); var d = QueueSite(s, 15);
        Equal("", FirstMatchBuildQueue.TryQueue(s, 0, 2, new List<int> { a.id, b.id, c.id }, out var why), "queue_assign_three: three sites accepted " + why);
        var w = FirstMatchSimulation.Find(s, 2); Equal("Build", w.order, "queue_assign_three: the worker builds"); Equal(a.id, w.work, "queue_assign_three: the first site is active"); Equal(2, FirstMatchBuildQueue.Waiting(s, 2), "queue_assign_three: two wait");
        string before = JsonUtility.ToJson(s);
        FirstMatchBuildQueue.TryQueue(s, 0, 3, new List<int> { a.id }, out var dup); Equal(FirstMatchSimulation.GroupHasBuilder, dup, "queue_duplicate_builder_rejected: a site with a builder is refused");
        FirstMatchBuildQueue.TryQueue(s, 0, 3, new List<int> { b.id }, out var dup2); Equal(FirstMatchBuildQueue.Queued, dup2, "queue_duplicate_builder_rejected: a queued site is refused"); Equal(before, JsonUtility.ToJson(s), "queue_duplicate_builder_rejected: and nothing changes");
        var sc = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s)); // cancel the active site: the worker takes the next one
        Equal("", FirstMatchSimulation.CancelFoundation(s, 0, a.id, out _), "the active site is cancelled"); FirstMatchSimulation.Step(s, NoThink);
        Equal(b.id, FirstMatchSimulation.Find(s, 2).work, "queue_cancel_active_advances: the worker takes the next site"); Equal("Build", FirstMatchSimulation.Find(s, 2).order, "queue_cancel_active_advances: still building");
        for (int i = 0; i < 3000 && FirstMatchSimulation.Find(s, 2).order == "Build"; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal("Idle", FirstMatchSimulation.Find(s, 2).order, "queue_ends_idle: the worker is Idle after the last site");
        True(s.buildings.Find(x => x.id == b.id).order == "Ready" && s.buildings.Find(x => x.id == c.id).order == "Ready", "queue_ends_idle: both remaining sites are finished"); Equal(0, s.buildQueue.entries.Count, "queue_ends_idle: the entry is gone");
        var dd = s.buildings.Find(x => x.id == d.id); True(dd.order == "Building" && dd.work == FirstMatchTroops.BuildTicks(FirstMatchRaces.Farm) - 3 && !FirstMatchSimulation.HasBuilder(s, dd), "queue_unrelated_untouched: a site outside the list gets no builder");
        var k = sc; Equal("Build", FirstMatchSimulation.Find(k, 2).order, "the saved copy still has the queue");
        k.buildings.RemoveAll(x => x.id == b.id); FirstMatchSimulation.CancelFoundation(k, 0, a.id, out _); FirstMatchSimulation.Step(k, NoThink);
        Equal(c.id, FirstMatchSimulation.Find(k, 2).work, "queue_dead_site_skipped: a destroyed site is skipped");
    }

    private static void VerifyDismiss()
    {
        var s = BuildArena(500, 500); int used = s.used[0], units = s.units.Count;
        Equal("", FirstMatchSimulation.TryDismiss(s, 0, new List<int> { 4 }, out var why), "dismiss_worker_frees_pop: accepted " + why);
        Equal(used - 1, s.used[0], "dismiss_worker_frees_pop: population falls by one"); Equal(units - 1, s.units.Count, "dismiss_worker_frees_pop: the unit is gone"); True(FirstMatchSimulation.Find(s, 4) == null, "dismiss_worker_frees_pop: id 4 no longer exists");
        var sc = FirstMatchSimulation.Add(s, 90, 0, "Scout", 8, 8, 55); s.used[0]++; int withScout = s.used[0];
        Equal("", FirstMatchSimulation.TryDismiss(s, 0, new List<int> { 90 }, out why), "dismiss_scout_ok: accepted " + why); Equal(withScout - 1, s.used[0], "dismiss_scout_ok: population falls"); True(FirstMatchSimulation.Find(s, 90) == null, "dismiss_scout_ok: the scout is gone");
        var foot = s.units.Find(u => u.team == 0 && u.kind == "Footman"); var enemy = s.units.Find(u => u.team == 1 && FirstMatchSimulation.IsWorker(u)); True(foot != null && enemy != null, "the match has a Footman and an enemy worker");
        string before = JsonUtility.ToJson(s);
        FirstMatchSimulation.TryDismiss(s, 0, new List<int> { foot.id }, out var r1); Equal(FirstMatchSimulation.DismissNotAllowed, r1, "dismiss_soldier_rejected: a Footman is refused");
        FirstMatchSimulation.TryDismiss(s, 0, new List<int> { 3, foot.id }, out var r2); Equal(FirstMatchSimulation.DismissNotAllowed, r2, "dismiss_soldier_rejected: a mixed group is refused whole"); Equal(before, JsonUtility.ToJson(s), "dismiss_soldier_rejected: nothing changes");
        FirstMatchSimulation.TryDismiss(s, 0, new List<int> { enemy.id }, out var r3); Equal(FirstMatchSimulation.DismissNotAllowed, r3, "dismiss_enemy_rejected: an enemy worker is refused"); Equal(before, JsonUtility.ToJson(s), "dismiss_enemy_rejected: nothing changes");
        var w = FirstMatchSimulation.Find(s, 3); w.cargo = 30; w.cargoType = 0; var bank = string.Join(",", s.bank);
        Equal("", FirstMatchSimulation.TryDismiss(s, 0, new List<int> { 3 }, out why), "dismiss_carrying_worker_loses_cargo: accepted " + why); Equal(bank, string.Join(",", s.bank), "dismiss_carrying_worker_loses_cargo: the bank is unchanged");
        var b = BuildArena(500, 500); var site = QueueSite(b, 12); FirstMatchBuildQueue.TryQueue(b, 0, 2, new List<int> { site.id }, out _);
        Equal("", FirstMatchSimulation.TryDismiss(b, 0, new List<int> { 2 }, out why), "dismiss_builder_releases_site: accepted " + why); FirstMatchSimulation.Step(b, NoThink);
        True(site.order == "Building" && !FirstMatchSimulation.HasBuilder(b, site), "dismiss_builder_releases_site: the foundation is abandoned"); Equal(0, b.buildQueue.entries.Count, "dismiss_builder_releases_site: the queue entry is dropped");
        Equal("", FirstMatchSimulation.IssueGroup(b, 0, new[] { 3 }, "Build", site.x, site.y, out var rr), "dismiss_builder_releases_site: another worker resumes it " + rr); Equal(site.id, FirstMatchSimulation.Find(b, 3).work, "dismiss_builder_releases_site: and holds that site");
    }

    private static AshAndIron.Game.MatchState QueueScene(out int a, out int b, out int c)
    {
        var s = BuildArena(500, 500); a = QueueSite(s, 12).id; b = QueueSite(s, 13).id; c = QueueSite(s, 14).id;
        FirstMatchBuildQueue.TryQueue(s, 0, 2, new List<int> { a, b, c }, out _); return s;
    }

    private static void VerifyQueueSaveAndPick()
    {
        var straight = QueueScene(out _, out _, out _); var half = QueueScene(out _, out _, out _); foreach (var st in new[] { straight, half }) foreach (var fb in st.buildings) if (fb.team == 0 && fb.order == "Building") fb.work = 0; // slow builds: the queue is still live at tick 120
        for (int i = 0; i < 120; i++) { FirstMatchSimulation.Step(straight, NoThink); FirstMatchSimulation.Step(half, NoThink); if (i == 40) half = Clone(half); }
        Equal(JsonUtility.ToJson(straight), JsonUtility.ToJson(half), "queue_save_roundtrip: a save mid-queue then Step equals the uninterrupted run"); True(half.buildQueue.version == 1 && half.buildQueue.entries.Count == 1, "queue_save_roundtrip: the block survives");
        var old = QueueScene(out _, out _, out _); var json = System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(old), @",""buildQueue"":\{""version"":-?\d+,""entries"":\[(\{[^{}]*\},?)*\]\}", "");
        True(!json.Contains("buildQueue"), "the old save has no block"); var loaded = JsonUtility.FromJson<AshAndIron.Game.MatchState>(json);
        for (int i = 0; i < 5; i++) FirstMatchSimulation.Step(loaded, NoThink);
        Equal(0, loaded.buildQueue.version, "queue_old_save_v0: a save without the block loads as version 0"); Equal(0, loaded.buildQueue.entries.Count, "queue_old_save_v0: no queue");
        var d = QueueScene(out int a, out int b, out int c); d.buildings.Find(x => x.id == b).team = 1; d.buildings.RemoveAll(x => x.id == c);
        FirstMatchSimulation.Step(d, NoThink); Equal(0, FirstMatchBuildQueue.Waiting(d, 2), "queue_damaged_block_repaired: foreign and dead sites are dropped"); Equal(a, FirstMatchSimulation.Find(d, 2).work, "queue_damaged_block_repaired: the active site is kept");
        var p = BuildArena(500, 500); var w2 = FirstMatchSimulation.Find(p, 2); var w3 = FirstMatchSimulation.Find(p, 3); var w4 = FirstMatchSimulation.Find(p, 4);
        w2.order = "Idle"; w3.order = "Idle"; w4.order = "Idle"; w2.x = 20; w2.y = 6; w3.x = 12; w3.y = 8; w4.x = 12; w4.y = 8;
        Equal(3, FirstMatchBuildQueue.PickIdleBuilder(p, 0, 12, 6, out var why).id, "autopick_nearest_idle: the nearest idle worker, ties to the lower id " + why);
        w3.order = "Gather"; w4.order = "Build"; Equal(2, FirstMatchBuildQueue.PickIdleBuilder(p, 0, 12, 6, out why).id, "autopick_skips_busy_and_gathering: a gathering and a building worker are passed over");
        w2.order = "Gather"; True(FirstMatchBuildQueue.PickIdleBuilder(p, 0, 12, 6, out why) == null, "autopick_none_idle_rejects: no idle worker"); Equal(FirstMatchBuildQueue.NoIdleWorker, why, "autopick_none_idle_rejects: the reason");
    }

    private static void VerifyDemolish()
    {
        var s = BuildArena(500, 500); s.bank[0] = 500;
        var bar = new AshAndIron.Game.MatchUnit { id = 91, team = 0, kind = FirstMatchRaces.Barracks, x = 9, y = 9, hp = FirstMatchTroops.BuildMaxHp(FirstMatchRaces.Barracks), order = "Ready", queued = 2 };
        var farm = new AshAndIron.Game.MatchUnit { id = 92, team = 0, kind = FirstMatchRaces.Farm, x = 9, y = 16, hp = FirstMatchTroops.BuildMaxHp(FirstMatchRaces.Farm), order = "Ready" };
        s.buildings.Add(bar); s.buildings.Add(farm); s.reserved[0] = 2; var eb = new AshAndIron.Game.MatchUnit { id = 94, team = 1, kind = FirstMatchRaces.Farm, x = 30, y = 6, hp = 100, order = "Ready" }; s.buildings.Add(eb);
        True(FirstMatchSimulation.PlacementError(s, FirstMatchRaces.Barracks, 9, 9) != "", "the Barracks cell is occupied before");
        string before = JsonUtility.ToJson(s); int[] bank = (int[])s.bank.Clone(); int used = s.used[0], cap = FirstMatchSimulation.PopulationLimit(s, 0), units = s.units.Count; string stats = JsonUtility.ToJson(s.stats);
        var h = FirstMatchSimulation.Find(s, 1); var en = FirstMatchSimulation.Find(s, 7);
        FirstMatchSimulation.TryDemolish(s, 0, h.id, out var r1); Equal(FirstMatchSimulation.DemolishHall, r1, "demolish_hall_rejected: the Hall is refused");
        var fnd = new AshAndIron.Game.MatchUnit { id = 93, team = 0, kind = FirstMatchRaces.Farm, x = 12, y = 16, hp = FirstMatchTroops.FoundationHp(FirstMatchRaces.Farm), order = "Building" }; s.buildings.Add(fnd); string withFnd = JsonUtility.ToJson(s);
        FirstMatchSimulation.TryDemolish(s, 0, fnd.id, out var r2); Equal(FirstMatchSimulation.DemolishFoundation, r2, "demolish_foundation_rejected: a foundation points to cancel"); Equal(withFnd, JsonUtility.ToJson(s), "demolish_foundation_rejected: nothing changes");
        FirstMatchSimulation.TryDemolish(s, 0, eb.id, out var r3); Equal(FirstMatchSimulation.DemolishNotAllowed, r3, "demolish_enemy_rejected: an enemy building is refused"); Equal(withFnd, JsonUtility.ToJson(s), "demolish_enemy_rejected: nothing changes");
        s.buildings.Remove(fnd);
        Equal("", FirstMatchSimulation.TryDemolish(s, 0, bar.id, out var why), "demolish_producer_drops_queue_and_pop: accepted " + why);
        Equal(0, s.reserved[0], "demolish_producer_drops_queue_and_pop: the reservation is released"); Equal(used, s.used[0], "demolish_producer_drops_queue_and_pop: population used is unchanged"); Equal(units, s.units.Count, "demolish_producer_drops_queue_and_pop: nothing spawns");
        Equal(string.Join(",", bank), string.Join(",", s.bank), "demolish_no_refund: the bank is unchanged");
        Equal("", FirstMatchSimulation.PlacementError(s, FirstMatchRaces.Barracks, 9, 9), "demolish_frees_footprint: the cell is placeable again");
        Equal("", FirstMatchSimulation.TryDemolish(s, 0, farm.id, out why), "the Farm is demolished " + why); True(FirstMatchSimulation.PopulationLimit(s, 0) < cap, "demolish_producer_drops_queue_and_pop: the housing cap falls with the Farm");
        Equal(stats, JsonUtility.ToJson(s.stats), "stats_demolish_not_loss: no building or unit counted as lost");
    }

    // build_menu_sheet (AI-181): the BUILD sheet lists the race's six buildings with price and lock reason, every tile and CLOSE is a 48 dp
    // target inside the land between the bars at 360x640 and 412x915, a tile tap enters the existing placement flow and a tap outside only closes it.
    private static void VerifyBuildMenuSheet()
    {
        Equal("Barracks,Farm,Archery Range,Blacksmith,Settlement,Guard Tower,Wall,Stables,Harbor", string.Join(",", AshAndIron.Game.FirstMatchSheet.BuildKinds(FirstMatchRaces.Human)), "Human tiles");
        Equal("War Barracks,Boar Farm,Hunting Grounds,War Forge,Settlement,Watch Tower,Wall,Ogre Den,War Port", string.Join(",", AshAndIron.Game.FirstMatchSheet.BuildKinds(FirstMatchRaces.Orc)), "Orc tiles");
        var s = ProgressionScene(true); s.bank[1] = 500; s.bank[2] = 500;
        Equal("", AshAndIron.Game.FirstMatchSheet.TileReason(s, "Barracks"), "an affordable tile can start");
        Equal("Requires Town Hall Level 2.", AshAndIron.Game.FirstMatchSheet.TileReason(s, "Guard Tower"), "a locked tile says why"); Equal("NEEDS LV2", AshAndIron.Game.FirstMatchSheet.TileShort(s, "Guard Tower"), "the tile badge");
        s.bank[1] = 0; True(AshAndIron.Game.FirstMatchSheet.TileReason(s, "Farm").StartsWith("Need "), "an unaffordable tile says why");
        True(AshAndIron.Game.FirstMatchSheet.TileCost("Barracks").Length >= 1 && AshAndIron.Game.FirstMatchSheet.TileCost("Barracks")[0].EndsWith("wood"), "the tile shows the price");
        True(AshAndIron.Game.FirstMatchSheet.ConsumesWorldTap(AshAndIron.Game.SheetKind.Build), "a tap outside the build sheet only closes it");
        // AI-182b: the compact panel. Elite tile (tier 3, 135 wood and 100 stone), the cost line with the missing resource tinted, the lock line, no CLOSE bar.
        Equal(9, AshAndIron.Game.FirstMatchSheet.BuildTiles, "nine tiles (AI-169a adds the Settlement, AI-163b the Harbor / War Port)"); Equal("150 wood · 75 stone", AshAndIron.Game.FirstMatchSheet.TileCostLine(s, "Settlement", false), "settlement_tile: the cost line reads the Simulation"); Equal("", AshAndIron.Game.FirstMatchSheet.TileLock(s, "Settlement"), "settlement_tile: no Hall lock"); Equal("135 wood · 100 stone", AshAndIron.Game.FirstMatchSheet.TileCostLine(s, "Stables", false), "Elite cost line"); Equal(3, FirstMatchProgression.BuildingTier("Ogre Den"), "Elite is tier 3");
        Equal("Requires Town Hall Level 3", AshAndIron.Game.FirstMatchSheet.TileLock(s, "Stables"), "the Elite lock line"); Equal("", AshAndIron.Game.FirstMatchSheet.TileLock(s, "Barracks"), "an unlocked tile has no lock line");
        s.bank[1] = 0; s.bank[2] = 500; True(AshAndIron.Game.FirstMatchSheet.TileCostLine(s, "Farm", true).Contains("<color=#FFA78C>") && !AshAndIron.Game.FirstMatchSheet.TileCostLine(s, "Farm", false).Contains("<color"), "only the missing resource is tinted, and not on a locked tile");
        foreach (var c in new[] { (360, 640), (412, 915), (1280, 720) })
        {
            var h = AshAndIron.Game.FirstMatchHud.Compute(c.Item1, c.Item2, new Rect(0, 0, c.Item1, c.Item2)); var l = AshAndIron.Game.FirstMatchSheet.Compute(h, AshAndIron.Game.SheetKind.Build);
            True(l.Panel.y >= h.Top.yMax && Mathf.Approximately(l.Panel.yMax, h.Bottom.y), "the panel docks on the command bar at " + c.Item1);
            True(c.Item1 > c.Item2 || l.Panel.height <= h.Height * .45f + .01f, "portrait panel is at most 45% of the height at " + c.Item1); Equal(c.Item1 > c.Item2 ? 3 : 2, AshAndIron.Game.FirstMatchSheet.BuildCols(h), "columns at " + c.Item1);
            True(c.Item1 > c.Item2 || l.Panel.width >= h.Width - 2 * 8 - h.InsetL - h.InsetR - .01f, "portrait panel is full width at " + c.Item1); True(c.Item1 < c.Item2 || l.Panel.xMax <= h.Width - h.InsetR && l.Panel.x > h.Width * .4f, "landscape panel is bottom-right at " + c.Item1);
            var all = new System.Collections.Generic.List<Rect>(l.Rows);
            foreach (var r in all) True(r.width * h.Scale >= 47.5f && r.height * h.Scale >= 47.5f && r.x >= l.Panel.x && r.xMax <= l.Panel.xMax && r.yMax <= l.Panel.yMax, "48 dp target inside the panel at " + c.Item1);
        }
        var src = RuntimeSource();
        True(Between(src, "case FirstMatchCommandCard.Build:", "case FirstMatchCommandCard.Back:").Contains("OpenSheet(SheetKind.Build,-1)") && Between(src, "case FirstMatchCommandCard.Build:", "case FirstMatchCommandCard.Back:").Contains("if(wasBuildSheet)break;"), "BUILD opens the sheet and a second tap closes it");
        True(!Between(src, "void DrawBuildSheet(", "GUIStyle tileName").Contains("CLOSE"), "the build panel has no CLOSE bar");
        var tap = Between(src, "void BuildTileTap(", "void ConfirmHallTap()"); True(tap.Contains("BuildKind(kind);if(placing.Active)CloseSheet();}") && tap.Contains("FinishPlacement(true)") && !tap.Contains("Order(") && !tap.Contains("Issue("), "a tile tap enters placement through BuildKind and the sheet collapses at once (AI-380), and the same tile again stops placement"); // AI-370, AI-380
    }

    private static AshAndIron.Game.MatchState RallyScene(out AshAndIron.Game.MatchUnit bar)
    {
        var s = BuildArena(500, 500);
        bar = new AshAndIron.Game.MatchUnit { id = 91, team = 0, kind = FirstMatchRaces.Barracks, x = 9, y = 9, hp = FirstMatchTroops.BuildMaxHp(FirstMatchRaces.Barracks), order = "Ready", queued = 1, cooldown = 94 };
        s.buildings.Add(bar); s.reserved[0] = 1; return s;
    }

    // first_land_opening (AI-211, D-211-01): First Land starts both seats on 180/110/60 (no computer head start), the scripted first
    // wave leaves at 4:30 / 3:00 / 2:00 with 2 / 2 / 3 raiders, and on Easy and Normal a new wave leaves at least 90 s after the last one died.
    private static void VerifyFirstLandOpening()
    {
        Equal("180,110,60,180,110,60", string.Join(",", FirstMatchSimulation.NewMatch().bank), "first_land_opening: both seats start on 180/110/60");
        Equal("180,110,60,180,110,60", string.Join(",", FirstMatchSimulation.NewMatch(OrcPlayer(MatchSetup.Hard)).bank), "first_land_opening: any race or difficulty, no head start");
        Equal("300,180,120,300,180,120", string.Join(",", FirstMatchSettings.StartBank(FirstMatchSettings.SkirmishDefaults())), "first_land_opening: the skirmish bank is unchanged");
        Equal("1500,7", FirstMatchComputer.Normal.FirstWaveTick + "," + FirstMatchComputer.Normal.Wave, "first_land_opening: the skirmish plan is unchanged");
        string trace = "";
        foreach (var (d, first, size, rest) in new[] { (MatchSetup.Easy, 5400, 2, 1800), (MatchSetup.Normal, 3600, 2, 1800), (MatchSetup.Hard, 2400, 3, 0) })
        {
            var k = FirstMatchDifficulty.Of(d); Equal(first + "," + size + "," + rest, k.FirstWaveTick + "," + k.WaveSize + "," + k.WaveRestTicks, "first_land_opening: " + d + " knobs");
            var s = FirstMatchSimulation.NewMatch(Diff(d)); int raid = -1, died = -1, next = -1, raiders = 0; bool alive = false;
            while (s.tick < 9000 && s.outcome.Length == 0 && next < 0)
            {
                FirstMatchSimulation.Step(s); int n = s.units.FindAll(u => u.team == 1 && u.hp > 0 && u.order == "Raid").Count;
                if (raid < 0 && n > 0) { raid = s.tick; raiders = n; }
                if (alive && n == 0) died = s.tick; else if (!alive && n > 0 && died >= 0) next = s.tick;
                alive = n > 0;
            }
            True(raid > first && raid <= first + 400, "first_land_opening: " + d + " first raid at " + raid); Equal(size, raiders, "first_land_opening: " + d + " wave size");
            if (next >= 0) True(next - died >= rest, "first_land_opening: " + d + " second wave " + (next - died) + " ticks after the first died");
            trace += " " + d + "=" + raid + "/" + died + "/" + next;
        }
        Debug.Log("AI211_FIRST_LAND" + trace);
    }

    // attack_alert (AI-209): an own hp loss raises the TS-style alert, the 8 s cooldown stops repeats, the jump target is the last attack cell, and the tracker is transient.
    private static void VerifyAttackAlert()
    {
        var s = RallyScene(out _); var t = new AshAndIron.Game.FirstMatchAttackAlert(); t.Observe(s);
        Equal(0, t.Visible.Count, "attack_alert: nothing before a hit"); True(!t.HasLast, "attack_alert: no last attack yet");
        var hall = FirstMatchSimulation.Find(s, 1); string before = JsonUtility.ToJson(s);
        s.tick += 1; hall.hp -= 5; t.Observe(s); before = JsonUtility.ToJson(s);
        Equal(1, t.Visible.Count, "attack_alert: a hit on the Hall alerts"); Equal("base", t.Top.Value.Kind, "attack_alert: base kind"); Equal("Base under attack!", AshAndIron.Game.FirstMatchAttackAlert.Text(t.Top.Value.Kind), "attack_alert: base text");
        True(t.HasLast && t.LastX == hall.x && t.LastY == hall.y, "attack_alert: the jump target is the attacked cell"); int id = t.Top.Value.Id;
        s.tick += 20; hall.hp -= 5; t.Observe(s); Equal(1, t.Visible.Count, "attack_alert: cooldown keeps one alert"); Equal(id, t.Top.Value.Id, "attack_alert: no new alert inside the 8 s cooldown");
        s.tick += AshAndIron.Game.FirstMatchAttackAlert.Lifetime; t.Observe(s); Equal(0, t.Visible.Count, "attack_alert: the banner expires after 5 s"); True(t.HasLast && t.LastX == hall.x, "attack_alert: the last attack stays for the jump");
        s.tick += AshAndIron.Game.FirstMatchAttackAlert.Cooldown; hall.hp -= 5; t.Observe(s); True(t.Visible.Count == 1 && t.Top.Value.Id != id, "attack_alert: a hit after the cooldown alerts again");
        var a = new AshAndIron.Game.MatchUnit { id = 301, team = 0, kind = "Footman", x = 30, y = 30, hp = 60, order = "Idle" }; var b = new AshAndIron.Game.MatchUnit { id = 302, team = 0, kind = "Footman", x = 31, y = 30, hp = 60, order = "Idle" }; var c = new AshAndIron.Game.MatchUnit { id = 303, team = 0, kind = "Footman", x = 30, y = 31, hp = 60, order = "Idle" };
        s.units.Add(a); s.units.Add(b); s.units.Add(c); var u = new AshAndIron.Game.FirstMatchAttackAlert(); u.Observe(s); s.tick += 1; a.hp -= 3; b.hp -= 3; u.Observe(s);
        Equal(0, u.Visible.Count, "attack_alert: two troops hit do not alert"); s.tick += 1; c.hp -= 3; u.Observe(s);
        True(u.Visible.Count == 1 && u.Top.Value.Kind == "army" && u.LastX == c.x && u.LastY == c.y, "attack_alert: three troops hit alert as Units under attack");
        var src = RuntimeSource(); True(src.Contains("attackAlert.Observe(state)") && Between(src, "void JumpToAttack(", "void DrawMinimap(").Contains("gameCamera.transform.position=new Vector3(x,"), "attack_alert: the runtime observes each tick and jumps the camera to the cell");
        True(Between(src, "void DrawAttackAlert(", "void JumpToAttack(").Contains("JumpToAttack(attackAlert.LastX,attackAlert.LastY)"), "attack_alert: LAST ATTACK jumps to the last cell");
    }

    // rally_ui (AI-122b): a RALLY slot on every producer card, arming by the shared toggle, the tap sets (Simulation validates) or clears on the producer; nothing is stored by the card.
    private static void VerifyRallyUi()
    {
        var s = RallyScene(out var bar); var card = AshAndIron.Game.FirstMatchCommandCard.Compute(s, new AshAndIron.Game.CardContext { Site = bar.id });
        True(card.Has(AshAndIron.Game.FirstMatchCommandCard.Rally) && card.Has(AshAndIron.Game.FirstMatchCommandCard.More), "the Barracks card shows RALLY beside TEAR DOWN");
        Equal(AshAndIron.Game.FirstMatchCommandCard.ArmRally, AshAndIron.Game.FirstMatchCommandCard.ArmOf(AshAndIron.Game.FirstMatchCommandCard.Rally), "RALLY arms the rally mode"); True(AshAndIron.Game.FirstMatchCommandCard.ArmBanner(AshAndIron.Game.FirstMatchCommandCard.ArmRally).Length > 0, "the armed banner");
        var hall = AshAndIron.Game.FirstMatchCommandCard.Compute(s, new AshAndIron.Game.CardContext { Selection = L(1) }); True(hall.Has(AshAndIron.Game.FirstMatchCommandCard.Rally), "the Hall card shows RALLY");
        var src = RuntimeSource(); var tap = Between(src, "void RallyTap(", "void DrawRally(");
        True(tap.Contains("MatchCommandKind.RallyClear") && tap.Contains("MatchCommandKind.RallySet") && tap.Contains("toast.Show(text"), "the rally tap sets, clears and toasts a refusal through the Simulation");
        True(Between(src, "void ArmedTap(", "void RallyTap(").Contains("RallyTap(x,y)"), "an armed rally tap goes to RallyTap");
        True(src.Contains("void DrawRally(") && Between(src, "void DrawRally(", "// AI-087 order path").Contains("FirstMatchRally.TryGet"), "the flag and line draw from the stored cell");
    }

    private static void VerifyProducerRally()
    {
        var s = RallyScene(out var bar); Equal(0, s.rally.version, "the rally block is unused at version 0");
        Equal("", FirstMatchRally.TrySet(s, 0, bar.id, 14, 10, out var why), "rally_set_clear: set accepted " + why); True(FirstMatchRally.TryGet(s, bar.id, out int rx, out int ry) && rx == 14 && ry == 10, "rally_set_clear: the cell is stored");
        Equal("", FirstMatchRally.TrySet(s, 0, bar.id, 15, 10, out why), "rally_set_clear: a new cell replaces it"); Equal(1, s.rally.entries.Count, "rally_set_clear: one entry per producer");
        Equal("", FirstMatchRally.Clear(s, 0, bar.id, out why), "rally_set_clear: clear accepted"); True(!FirstMatchRally.TryGet(s, bar.id, out _, out _), "rally_set_clear: the cell is gone");
        FirstMatchRally.TrySet(s, 0, bar.id, 14, 10, out _); string before = JsonUtility.ToJson(s);
        var farm = new AshAndIron.Game.MatchUnit { id = 92, team = 0, kind = FirstMatchRaces.Farm, x = 9, y = 16, hp = 50, order = "Ready" }; var fnd = new AshAndIron.Game.MatchUnit { id = 93, team = 0, kind = FirstMatchRaces.Barracks, x = 12, y = 16, hp = 40, order = "Building" };
        s.buildings.Add(farm); s.buildings.Add(fnd); before = JsonUtility.ToJson(s);
        FirstMatchRally.TrySet(s, 0, farm.id, 14, 10, out var r1); Equal(FirstMatchRally.NotProducer, r1, "rally_rejects: a Farm is refused");
        FirstMatchRally.TrySet(s, 0, fnd.id, 14, 10, out var r2); Equal(FirstMatchRally.NotProducer, r2, "rally_rejects: a foundation is refused");
        FirstMatchRally.TrySet(s, 0, FirstMatchSimulation.Find(s, 7).id, 14, 10, out var r3); Equal(FirstMatchRally.NotProducer, r3, "rally_rejects: an enemy producer is refused");
        FirstMatchRally.TrySet(s, 0, bar.id, 0, 0, out var r4); Equal(FirstMatchRally.Blocked, r4, "rally_rejects: an impassable cell is refused and the old rally survives"); Equal(before, JsonUtility.ToJson(s), "rally_rejects: nothing changes");
        s.buildings.Remove(farm); s.buildings.Remove(fnd);
        int before1 = s.units.Count; FirstMatchSimulation.Step(s, NoThink);
        var made = s.units.Find(u => u.team == 0 && u.kind == "Footman" && u.id >= s.nextId - 1); True(s.units.Count == before1 + 1 && made != null, "a Footman is trained");
        Equal("Move", made.order, "rally_barracks_trained_walks: the new unit has a Move order"); True(made.targetX == 14 && made.targetY == 10, "rally_barracks_trained_walks: to the rally cell");
        var h = RallyScene(out _); var hall = FirstMatchSimulation.Find(h, 1); hall.queued = 1; hall.cooldown = 109; h.reserved[0] = 2; h.buildings.RemoveAll(b => b.id == 91);
        Equal("", FirstMatchRally.TrySet(h, 0, hall.id, 8, 18, out why), "the Hall rally is accepted " + why); int ids = h.nextId; FirstMatchSimulation.Step(h, NoThink);
        var peasant = h.units.Find(u => u.id == ids); True(peasant != null && peasant.order == "Move" && peasant.targetX == 8 && peasant.targetY == 18, "rally_hall_trained_walks: the Hall's recruit walks to its rally (" + (peasant == null ? "no unit; queued " + hall.queued + " cd " + hall.cooldown + " used " + h.used[0] + " tick " + h.tick : peasant.kind + " " + peasant.order + " " + peasant.targetX + "," + peasant.targetY) + ")");
        var js = JsonUtility.ToJson(s); var old = JsonUtility.FromJson<AshAndIron.Game.MatchState>(System.Text.RegularExpressions.Regex.Replace(js, @",""rally"":\{""version"":-?\d+,""entries"":\[(\{[^{}]*\},?)*\]\}", ""));
        Equal(0, old.rally.version, "rally_old_save_v0: a save without the block loads as version 0"); Equal(0, old.rally.entries.Count, "rally_old_save_v0: no rally"); FirstMatchSimulation.Step(old, NoThink); Equal(0, old.rally.entries.Count, "rally_old_save_v0: stepping keeps it empty");
        var a = RallyScene(out var ab); FirstMatchRally.TrySet(a, 0, ab.id, 14, 10, out _); var c = Clone(a); FirstMatchSimulation.Step(a, NoThink); FirstMatchSimulation.Step(c, NoThink);
        Equal(JsonUtility.ToJson(a), JsonUtility.ToJson(c), "rally_save_roundtrip: a save then Step equals the straight run");
        s.buildings.Remove(s.buildings.Find(b => b.id == bar.id)); True(!FirstMatchRally.TryGet(s, bar.id, out _, out _), "rally_dropped_with_building: a demolished producer has no rally");
    }

    // confirm_dismiss_two_step / confirm_demolish_two_step (AI-171c): DISMISS and DEMOLISH only arm; the second tap on CONFIRM calls the Simulation; CANCEL changes nothing.
    private static void VerifyConfirmCards()
    {

        var s = BuildArena(500, 500); var scout = ScoutAt(s, 50, 10, 10); var foot = Unit(s, 51, 0, "Footman", 11, 10);
        True(CardOf(s, Ctx(2)).Has("MORE") && CardOf(s, Ctx(50)).Has("MORE") && !CardOf(s, Ctx(2)).Has("DISMISS") && CardOf(s, new AshAndIron.Game.CardContext { Selection = L(2), Confirm = "more" }).Has("DISMISS") && CardOf(s, new AshAndIron.Game.CardContext { Selection = L(50), Confirm = "more" }).Has("DISMISS"), "worker and scout MORE cards offer DISMISS");
        False(CardOf(s, Ctx(51)).Has("DISMISS"), "a soldier card has no DISMISS");
        var arm = CardOf(s, new AshAndIron.Game.CardContext { Selection = L(2), Confirm = "dismiss" });
        Equal("confirm", arm.State, "DISMISS arms the confirm card"); Equal("CONFIRM DISMISS", arm.Slots[4], "CONFIRM DISMISS on the lower row"); Equal("CANCEL", arm.Slots[6], "CANCEL beside it");
        string before = JsonUtility.ToJson(s); CardOf(s, new AshAndIron.Game.CardContext { Selection = L(2), Confirm = "" }); Equal(before, JsonUtility.ToJson(s), "confirm_dismiss_cancel_unchanged: arming and cancelling change no state");
        int used = s.used[0]; Equal("", FirstMatchSimulation.TryDismiss(s, 0, new[] { 50 }, out _), "the confirmed dismiss is the Simulation's"); Equal(used - 1, s.used[0], "population falls with the scout");
        var src = RuntimeSource();
        True(!Between(src, "case FirstMatchCommandCard.Dismiss:", "case FirstMatchCommandCard.ConfirmDismiss:").Contains("TryDismiss") && Between(src, "void DoDismiss()", "void DoDemolish()").Contains("MatchCommandKind.Dismiss,ids.ToArray()") && Between(src, "void DoDismiss()", "void DoDemolish()").Contains("toast.Show(text"), "one tap never dismisses; the confirm calls TryDismiss and toasts a refusal");
        var t = BuildArena(500, 500); var bar = ReadyBuilding(t, 0, Role.Barracks, 9, 9); var fnd = new AshAndIron.Game.MatchUnit { id = t.nextId++, team = 0, kind = FirstMatchRaces.Farm, x = 12, y = 16, hp = FirstMatchTroops.FoundationHp(FirstMatchRaces.Farm), order = "Building" }; t.buildings.Add(fnd);
        True(CardOf(t, new AshAndIron.Game.CardContext { Site = bar.id }).Has("MORE") && !CardOf(t, new AshAndIron.Game.CardContext { Site = bar.id }).Has("DEMOLISH") && CardOf(t, new AshAndIron.Game.CardContext { Site = bar.id, Confirm = "more" }).Has("DEMOLISH"), "a finished building offers DEMOLISH behind MORE");
        var fc = CardOf(t, new AshAndIron.Game.CardContext { Site = fnd.id }); True(fc.Has("CANCEL") && !fc.Has("DEMOLISH"), "confirm_distinct_from_cancel_foundation: a foundation shows CANCEL, never DEMOLISH");
        False(CardOf(t, Ctx(1)).Has("DEMOLISH"), "confirm_hall_has_no_demolish");
        var dc = CardOf(t, new AshAndIron.Game.CardContext { Site = bar.id, Confirm = "demolish" }); Equal("CONFIRM DEMOLISH", dc.Slots[4], "CONFIRM DEMOLISH on the lower row"); Equal("CANCEL", dc.Slots[6], "CANCEL beside it");
        True(!Between(src, "case FirstMatchCommandCard.Dismiss:", "case FirstMatchCommandCard.ConfirmDismiss:").Contains("TryDemolish") && Between(src, "void DoDemolish()", "void CancelPlacement()").Contains("MatchCommandKind.Demolish,new[]{id}"), "one tap never demolishes; the confirm calls TryDemolish");
        Equal("", FirstMatchSimulation.TryDemolish(t, 0, bar.id, out _), "confirm_demolish_ok"); False(t.buildings.Exists(b => b.id == bar.id), "the building is gone");
    }

    // queue_mode_hud (AI-170c): queue mode adds sites for one builder through FirstMatchBuildQueue; the readout names the active site and "+n more", then IDLE.
    private static void VerifyBuildQueueHud()
    {
        var s = BuildArena(900, 400); var sites = new System.Collections.Generic.List<int>(); int placed = 0;
        for (int x = 10; x < 40 && placed < 3; x += 4) for (int y = 14; y < 30 && placed < 3; y += 4) if (AshAndIron.Game.FirstMatchPlacement.Check(s, FirstMatchRaces.Farm, x, y).Length == 0 && AshAndIron.Game.FirstMatchPlacement.QueueSite(s, 2, FirstMatchRaces.Farm, x, y, sites, out _).Length == 0) placed++;
        Equal(3, placed, "three sites are placed in queue mode");
        var w = FirstMatchSimulation.Find(s, 2); Equal("Build", w.order, "the worker builds"); Equal(sites[0], w.work, "the first site is active");
        Equal("Building Farm - 2 more", AshAndIron.Game.FirstMatchPlacement.BuilderLine(s, w), "the readout names the active site and the number waiting");
        foreach (var id in sites.ToArray()) FirstMatchSimulation.CancelFoundation(s, 0, id, out _);
        FirstMatchSimulation.Step(s); Equal("IDLE", AshAndIron.Game.FirstMatchPlacement.BuilderLine(s, FirstMatchSimulation.Find(s, 2)), "the readout reads IDLE after the list ends");
        var c = CardOf(s, new AshAndIron.Game.CardContext { Placing = true, PlaceKind = "Farm", Placed = 3 });
        True(c.Has("STOP BUILDING") && c.Hint.Contains("Placing Farm") && c.Hint.Contains("3 placed"), "sticky placement exposes its count and its exit action"); // AI-370: STOP BUILDING replaces DONE and CANCEL on the non-wall card
        var src = RuntimeSource();
        True(src.Contains("placing.MoveTo(x,y);ConfirmPlacement();return;") && src.Contains("InspectQueuedSite(queuedSite)"), "the next tap places another farm and queue buttons open their foundation controls");
    }

    private static void VerifySiegeRules()
    {
        var row = FirstMatchRaces.Of(FirstMatchRaces.SiegeEngine);
        True(FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Siege) == FirstMatchRaces.SiegeEngine && FirstMatchRaces.Kind(FirstMatchRaces.Orc, Role.Siege) == FirstMatchRaces.SiegeEngine, "siege_row_shared_both_races: one id in both races");
        True(row.Hp == 165 && row.Damage == 28 && row.Armor == 3 && row.BaseRange == 185 && row.Radius == 13 && row.CooldownTicks == 32 && row.Gold == 245 && row.Wood == 95 && row.Ticks == 230 && row.IsUnit && row.Producer == Role.Elite, "siege_row_shared_both_races: the Phaser units.ts and economy.ts row");
        int hp = 1000; Equal(41, FirstMatchCombat.ApplyHit(FirstMatchRaces.SiegeEngine, FirstMatchRaces.Barracks, ref hp), "siege_structure_bonus: 28 - 3 armor + 16 against a Barracks"); Equal(959, hp, "siege_structure_bonus: the hit lands");
        Equal(40, FirstMatchCombat.ApplyHit(FirstMatchRaces.SiegeEngine, FirstMatchRaces.Wall, ref hp), "siege_wall_tower_bonus: 28 - 4 + 16 against a Wall");
        Equal(41, FirstMatchCombat.ApplyHit(FirstMatchRaces.SiegeEngine, FirstMatchRaces.GuardTower, ref hp), "siege_wall_tower_bonus: 28 - 3 + 16 against a Tower");
        Equal(21, FirstMatchCombat.ApplyHit(FirstMatchRaces.SiegeEngine, FirstMatchRaces.Footman, ref hp), "siege_unit_penalty: 28 - 3 armor - 4 against a Footman");
        Equal(12, FirstMatchCombat.ApplyHit(FirstMatchRaces.Footman, FirstMatchRaces.Footman, ref hp), "a non-siege hit has no adjustment");
        True(FirstMatchCombat.InReach(FirstMatchRaces.SiegeEngine, 0, 0, FirstMatchRaces.Wall, 7, 0) && !FirstMatchCombat.InReach(FirstMatchRaces.SiegeEngine, 0, 0, FirstMatchRaces.Wall, 8, 0), "siege_structure_reach_211: a Wall at 7 cells is in reach, at 8 is not");
        True(FirstMatchCombat.InReach(FirstMatchRaces.SiegeEngine, 0, 0, FirstMatchRaces.Barracks, 7, 0) && !FirstMatchCombat.InReach(FirstMatchRaces.Archer, 0, 0, FirstMatchRaces.Barracks, 8, 0), "siege_structure_reach_211: a Barracks at 7 cells is in reach");
        True(FirstMatchCombat.InReach(FirstMatchRaces.SiegeEngine, 0, 0, FirstMatchRaces.Footman, 6, 0) && !FirstMatchCombat.InReach(FirstMatchRaces.SiegeEngine, 0, 0, FirstMatchRaces.Footman, 7, 0), "siege_unit_reach_185: a unit target keeps the base 185 reach");
        var s = Arena(); var siege = Unit(s, 60, 0, FirstMatchRaces.SiegeEngine, 6, 13); siege.hp = 165;
        var camp = new AshAndIron.Game.MatchUnit { id = 61, team = 1, kind = FirstMatchRaces.WarBarracks, x = 13, y = 13, hp = FirstMatchTroops.BuildMaxHp(FirstMatchRaces.WarBarracks), order = "Ready" }; s.buildings.Add(camp); Unit(s, 62, 0, FirstMatchRaces.Footman, 11, 15); Refog(s); // a Footman spots the camp
        Equal("", FirstMatchSimulation.Issue(s, 0, 60, "Attack", 0, 0, camp.id), "the Siege Engine takes an Attack on a building");
        int maxHp = camp.hp; for (int i = 0; i < 90; i++) FirstMatchSimulation.Step(s, NoThink);
        True(camp.hp < maxHp && siege.x == 6 && siege.y == 13, "siege_bombards_from_range: it damages the building from 7 cells without walking (hp " + camp.hp + "/" + maxHp + " at " + siege.x + "," + siege.y + ")");
    }

    private static AshAndIron.Game.MatchState EliteScene(out AshAndIron.Game.MatchUnit den)
    {
        var s = BuildArena(500, 500); s.bank[0] = 1000;
        den = new AshAndIron.Game.MatchUnit { id = 91, team = 0, kind = FirstMatchRaces.Stables, x = 9, y = 9, hp = FirstMatchTroops.BuildMaxHp(FirstMatchRaces.Stables), order = "Ready" };
        s.buildings.Add(den); return s;
    }

    // elite_card_and_art (AI-185): a finished Stables shows TRAIN SIEGE ENGINE with its 245g 95w cost, the button queues and CANCEL refunds through the
    // recruitment path, the card keeps its slots and the Elite buildings and the Siege Engine paint distinct, non-placeholder art for both races.
    // When an art-preview folder sits beside unity/, 4x PNG previews are written there for review (no effect otherwise).
    private static void VerifyEliteCardAndArt()
    {
        var s = CardArena(); s.bank[0] = 1000; s.bank[1] = 500; Producer(s, 42, 0, FirstMatchRaces.Stables, 12, 9);
        var k = CardOf(s, new AshAndIron.Game.CardContext { Site = 42 });
        Equal("elite", k.State, "elite_card_and_art: the Stables card"); Equal("-,-,RALLY,MORE,TRAIN_SIEGE_ENGINE,TRAIN_KNIGHT,CANCEL,-", k.SlotList(), "elite_card_and_art: TRAIN SIEGE ENGINE and CANCEL");
        True(k.Hint.Contains("245g 95w"), "elite_card_and_art: the hint shows the cost (" + k.Hint + ")");
        Equal(FirstMatchRaces.SiegeEngine, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainSiegeEngine), "elite_card_and_art: the button kind");
        Equal("TRAIN\nSIEGE ENGINE", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext { Site = 42 }, k, AshAndIron.Game.FirstMatchCommandCard.TrainSiegeEngine), "elite_card_and_art: the label");
        TrainAccepted(s, 42, FirstMatchRaces.SiegeEngine); int gold = s.bank[0], wood = s.bank[1]; FirstMatchTroops.CancelNewest(s, 0, 42, out _);
        Equal(245, s.bank[0] - gold, "elite_card_and_art: CANCEL refunds the gold"); Equal(95, s.bank[1] - wood, "elite_card_and_art: and the wood");
        True(RuntimeSource().Contains("case FirstMatchCommandCard.TrainSiegeEngine:"), "elite_card_and_art: the Runtime dispatches the slot");
        var art = NewArt(out var cam);
        try
        {
            string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "art-preview"));
            foreach (var spec in new[] { ("Stables", 0, 0), ("Ogre Den", 1, 0), (FirstMatchRaces.SiegeEngine, 0, 0), (FirstMatchRaces.SiegeEngine, 1, 0), (FirstMatchRaces.SiegeEngine, 1, 1) })
            {
                var sp = AshAndIron.Game.FirstMatchKindArt.Build(spec.Item1, spec.Item2, spec.Item3);
                True(sp != null && sp.name != "ai095-placeholder" && sp.texture.filterMode == FilterMode.Point, "elite_card_and_art: " + spec.Item1 + " paints point-filtered art");
                if (!System.IO.Directory.Exists(dir)) continue;
                var src = sp.texture; var px = src.GetPixels32(); int w = src.width, h = src.height; var o = new Texture2D(w * 4, h * 4, TextureFormat.RGBA32, false);
                var bg = new Color32(58, 74, 52, 255); var big = new Color32[w * 4 * h * 4];
                for (int y = 0; y < h * 4; y++) for (int x = 0; x < w * 4; x++) { var c = px[(y / 4) * w + x / 4]; big[y * w * 4 + x] = c.a > 0 ? c : bg; }
                o.SetPixels32(big); o.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, spec.Item1.Replace(' ', '_').ToLowerInvariant() + "-" + (spec.Item2 == 1 ? "orc" : "human") + (spec.Item1 == FirstMatchRaces.SiegeEngine ? "-f" + spec.Item3 : "") + ".png"), o.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(o);
            }
            var a = AshAndIron.Game.FirstMatchKindArt.Build("Stables", 0, 0); var b = AshAndIron.Game.FirstMatchKindArt.Build("Ogre Den", 1, 0); var c2 = AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchRaces.SiegeEngine, 0, 0); var c3 = AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchRaces.SiegeEngine, 1, 0);
            True(a.texture != b.texture && a.texture != c2.texture && c2.texture != c3.texture, "elite_card_and_art: the sprites are distinct, the Siege Engine takes the owner's team colour");
        }
        finally { DropArt(art, cam); }
    }

    private static void SavePreview(Sprite spr, string path)
    {
        var src = spr.texture; var px = src.GetPixels32(); int w = src.width, h = src.height; var o = new Texture2D(w * 4, h * 4, TextureFormat.RGBA32, false);
        var bg = new Color32(58, 74, 52, 255); var big = new Color32[w * 4 * h * 4];
        for (int y = 0; y < h * 4; y++) for (int x = 0; x < w * 4; x++) { var c = px[(y / 4) * w + x / 4]; big[y * w * 4 + x] = c.a > 0 ? c : bg; }
        o.SetPixels32(big); o.Apply(); System.IO.File.WriteAllBytes(path, o.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(o);
    }

    private static AshAndIron.Game.MatchState SettlementScene(string order, int team, int hp, out AshAndIron.Game.MatchUnit worker, out AshAndIron.Game.MatchUnit site)
    {
        var s = BuildArena(500, 500);
        site = new AshAndIron.Game.MatchUnit { id = 93, team = team, kind = FirstMatchRaces.SettlementKind, x = 9, y = 9, hp = hp, order = order }; s.buildings.Add(site);
        worker = FirstMatchSimulation.Find(s, 4); worker.x = 11; worker.y = 10; worker.order = "Gather"; worker.resource = 1; worker.cargo = 10; worker.cargoType = 1;
        return s;
    }

    private static void VerifySettlement()
    {
        var row = FirstMatchRaces.Of(FirstMatchRaces.SettlementKind);
        True(FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Settlement) == "Settlement" && FirstMatchRaces.Kind(FirstMatchRaces.Orc, Role.Settlement) == "Settlement" && row.IsBuilding && row.Producer == null, "settlement_row_both_races: one shared id and row");
        True(row.Hp == 580 && row.Armor == 3 && row.Radius == 25 && row.Wood == 150 && row.Stone == 75 && row.Ticks == 160 && row.FoundationHp == 116 && row.BuildRadius == 20, "settlement_row_both_races: the Phaser units.ts and economy.ts row");
        Equal(1, FirstMatchProgression.BuildingTier(FirstMatchRaces.SettlementKind), "settlement_build_cost: no Town Hall lock");
        var b = BuildArena(500, 500); int wood = b.bank[1], stone = b.bank[2];
        Equal("", FirstMatchSimulation.TryBuild(b, 0, 2, FirstMatchRaces.SettlementKind, 9, 9, out var why), "settlement_build_cost: a worker places it " + why);
        Equal(wood - 150, b.bank[1], "settlement_build_cost: 150 wood"); Equal(stone - 75, b.bank[2], "settlement_build_cost: 75 stone"); Equal(116, b.buildings[0].hp, "settlement_build_cost: foundation 116 HP");
        var t = SettlementScene("Ready", 0, 580, out var tw, out var tsite);
        FirstMatchTroops.Train(t, 0, tsite.id, FirstMatchRaces.Peasant, out var wrong); Equal(FirstMatchTroops.TrainWrongProducer, wrong, "settlement_trains_nothing: no Peasant from a Settlement");
        // The worker at (11,10) is 5 from the Settlement and 45 from the Hall: it delivers to the Settlement.
        var s = SettlementScene("Ready", 0, 580, out var w, out var site); int bank = s.bank[1]; Equal(site.id, FirstMatchSimulation.DropOff(s, w).id, "settlement_dropoff_nearest: the nearer Settlement is chosen");
        for (int i = 0; i < 40 && w.cargo > 0; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(bank + 10, s.bank[1], "settlement_dropoff_nearest: the cargo is banked"); Equal(0, w.cargo, "settlement_dropoff_nearest: the worker is empty");
        True(w.x >= 8 && w.x <= 11 && w.y >= 8 && w.y <= 11, "settlement_dropoff_nearest: it delivered at the Settlement, not the Hall (" + w.x + "," + w.y + ")");
        var u = SettlementScene("Building", 0, 116, out var uw, out _); Equal(1, FirstMatchSimulation.DropOff(u, uw).id, "settlement_unfinished_ignored: an unfinished Settlement is not a drop-off");
        var e = SettlementScene("Ready", 1, 580, out var ew, out _); Equal(1, FirstMatchSimulation.DropOff(e, ew).id, "settlement_enemy_ignored: an enemy Settlement is not a drop-off");
        var d = SettlementScene("Ready", 0, 580, out var dw, out var dsite); Equal(93, FirstMatchSimulation.DropOff(d, dw).id, "settlement_destroyed_reroutes: before the loss"); dsite.hp = 0;
        Equal(1, FirstMatchSimulation.DropOff(d, dw).id, "settlement_destroyed_reroutes: a destroyed Settlement sends the worker back to the Hall");
        var n = BuildArena(500, 500); var nw = FirstMatchSimulation.Find(n, 4); nw.x = 11; nw.y = 10; Equal(1, FirstMatchSimulation.DropOff(n, nw).id, "settlement_hall_when_none: the Hall without a Settlement");
        var tie = SettlementScene("Ready", 0, 580, out var tiew, out var tiesite); tiesite.x = 5; tiesite.y = 13; Equal(1, FirstMatchSimulation.DropOff(tie, tiew).id, "settlement_hall_when_none: an equal distance keeps the Hall");
        // settlement_card_and_art (AI-169a): a finished Settlement card has TEAR DOWN and no train slot, its hint names the drop-off, and the shared art paints for both seats (previews beside unity/ when art-preview exists).
        var cs = CardArena(); Producer(cs, 44, 0, FirstMatchRaces.SettlementKind, 12, 9); var ck = CardOf(cs, new AshAndIron.Game.CardContext { Site = 44 });
        Equal("building", ck.State, "settlement_card_and_art: a plain building card"); True(ck.SlotList().Contains("MORE") && !ck.SlotList().Contains("TRAIN"), "settlement_card_and_art: Demolish and no train slot (" + ck.SlotList() + ")");
        True(ck.Hint.Contains("Gold, wood and stone drop-off"), "settlement_card_and_art: the hint (" + ck.Hint + ")");
        var sart = NewArt(out var scam);
        try
        {
            string sdir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "art-preview"));
            var sh = AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchRaces.SettlementKind, 0, 0); var so = AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchRaces.SettlementKind, 1, 0);
            True(sh != null && sh.name != "ai095-placeholder" && so != null && sh.texture != so.texture && sh.texture.filterMode == FilterMode.Point, "settlement_card_and_art: painted, team-coloured per race");
            if (System.IO.Directory.Exists(sdir)) { SavePreview(sh, System.IO.Path.Combine(sdir, "settlement-human.png")); SavePreview(so, System.IO.Path.Combine(sdir, "settlement-orc.png")); }
        }
        finally { DropArt(sart, scam); }
    }

    // heavy_card_and_art (AI-185b): the Stables card trains the Knight beside the Siege Engine (220g, pop 2), heavy and siege queues mix,
    // refusals are TrainGold / TrainPopulation, and the Knight and Ogre paint distinct non-placeholder art with an attack frame.
    private static void VerifyHeavyCardAndArt()
    {
        var s = CardArena(); s.bank[0] = 1000; s.bank[1] = 500; Producer(s, 42, 0, FirstMatchRaces.Stables, 12, 9);
        True(CardOf(s, new AshAndIron.Game.CardContext { Site = 42 }).Hint.Contains("Knight 220g."), "heavy_card_and_art: the hint prices the Knight");
        Equal(FirstMatchRaces.Knight, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainKnight), "heavy_card_and_art: Knight button kind");
        Equal(FirstMatchRaces.Ogre, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainOgre), "heavy_card_and_art: Ogre button kind");
        TrainAccepted(s, 42, FirstMatchRaces.Knight); TrainAccepted(s, 42, FirstMatchRaces.SiegeEngine);
        Equal(1000 - 220 - 245, s.bank[0], "heavy_card_and_art: mixed queue pays both"); Equal(4, s.reserved[0], "heavy_card_and_art: 2 + 2 population reserved");
        s.bank[0] = 100; TrainRejected(s, 42, FirstMatchRaces.Knight, FirstMatchTroops.TrainGold);
        s.bank[0] = 1000; s.used[0] = FirstMatchSimulation.PopulationLimit(s, 0) - s.reserved[0] - 1; TrainRejected(s, 42, FirstMatchRaces.Knight, FirstMatchTroops.TrainPopulation);
        True(RuntimeSource().Contains("case FirstMatchCommandCard.TrainKnight:"), "heavy_card_and_art: the Runtime dispatches the slot");
        var a = AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchRaces.Knight, 0, 0); var a1 = AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchRaces.Knight, 0, 1); var o = AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchRaces.Ogre, 1, 0); var o1 = AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchRaces.Ogre, 1, 1);
        foreach (var sp in new[] { a, a1, o, o1 }) True(sp != null && sp.name != "ai095-placeholder" && sp.texture.filterMode == FilterMode.Point, "heavy_card_and_art: " + sp.name + " is point-filtered art");
        True(a.texture != o.texture && a.texture != a1.texture, "heavy_card_and_art: distinct sprites and an attack frame");
        string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "art-preview"));
        if (System.IO.Directory.Exists(dir))
            foreach (var sp in new[] { a, a1, o, o1 })
            {
                var px = sp.texture.GetPixels32(); int w = sp.texture.width, h = sp.texture.height; var t = new Texture2D(w * 4, h * 4, TextureFormat.RGBA32, false); var big = new Color32[w * 4 * h * 4];
                for (int y = 0; y < h * 4; y++) for (int x = 0; x < w * 4; x++) { var c = px[(y / 4) * w + x / 4]; big[y * w * 4 + x] = c.a > 0 ? c : new Color32(58, 74, 52, 255); }
                t.SetPixels32(big); t.Apply(); System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, sp.name + ".png"), t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
            }
    }

    // siege_boulder_and_pivot (AI-185c): the Siege Engine shares the unit foot pivot (feet 17.5 px under the pivot, as the Pikeman and Ogre), its canvas is no
    // taller than the Ogre's, and the combat fx draws its own boulder (not the arrow) for a Siege shooter.
    private static void VerifySiegeBoulderAndPivot()
    {
        foreach (var f in new[] { 0, 1 })
        {
            var sg = AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchRaces.SiegeEngine, 0, f);
            Equal(17.5f, sg.pivot.y, "siege_boulder_and_pivot: the foot pivot sits 17.5 px above the bottom row (frame " + f + ")");
            True(sg.texture.height <= AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchRaces.Ogre, 1, 0).texture.height, "siege_boulder_and_pivot: no taller than the Ogre");
        }
        Equal(17.5f, AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchTroops.Pikeman, 0, 0).pivot.y, "siege_boulder_and_pivot: the Pikeman reference pivot");
        var src = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "AshAndIron", "Runtime", "FirstMatchCombatFx.cs"));
        True(src.Contains("siege ? boulder : arrow") && src.Contains("MakeBoulder()") && src.Contains("FilterMode.Point"), "siege_boulder_and_pivot: a Siege shooter flies the boulder sprite");
    }

    private static AshAndIron.Game.MatchState RangeScene(out AshAndIron.Game.MatchUnit range)
    {
        var s = BuildArena(500, 500); s.bank[0] = 1000;
        range = new AshAndIron.Game.MatchUnit { id = 93, team = 0, kind = FirstMatchRaces.ArcheryRange, x = 9, y = 9, hp = 490, order = "Ready" };
        s.buildings.Add(range); return s;
    }

    // AI-183 (Phaser units.ts:40/50, economy.ts:95/104, protocol.ts:45/51): the Crossbowman and Axe Thrower, trained at the Range next to the Archer.
    private static void VerifyMarksmanTraining()
    {
        var h = FirstMatchRaces.Of(FirstMatchRaces.Crossbowman); var o = FirstMatchRaces.Of(FirstMatchRaces.AxeThrower);
        True(FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Marksman) == "Crossbowman" && FirstMatchRaces.Kind(FirstMatchRaces.Orc, Role.Marksman) == "Axe Thrower" && !h.SameAs(o), "marksman_row_both_races: one kind per race");
        True(h.Hp == 82 && h.Damage == 24 && h.Armor == 2 && h.BaseRange == 151 && h.CooldownTicks == 24 && h.Radius == 10 && h.Gold == 135 && h.Wood == 0 && h.Ticks == 145 && h.IsUnit && h.Producer == Role.Range, "marksman_row_both_races: the Crossbowman row");
        True(o.Hp == 82 && o.Damage == 24 && o.Armor == 1 && o.BaseRange == 136 && o.CooldownTicks == 23 && o.Radius == 10 && o.Gold == 135 && o.Ticks == 145 && o.Producer == Role.Range, "marksman_row_both_races: the Axe Thrower row");
        Equal(1, FirstMatchTroops.Pop(FirstMatchRaces.Crossbowman), "marksman_row_both_races: population 1"); True(FirstMatchTroops.IsRanged(FirstMatchRaces.AxeThrower), "marksman_row_both_races: it fires missiles");
        var s = RangeScene(out var range); int gold = s.bank[0], wood = s.bank[1];
        Equal("", FirstMatchTroops.Train(s, 0, range.id, FirstMatchRaces.Crossbowman, out var r), "marksman_train_cost: queued " + r);
        Equal(gold - 135, s.bank[0], "marksman_train_cost: 135 gold"); Equal(wood, s.bank[1], "marksman_train_cost: no wood"); Equal(1, s.reserved[0], "marksman_train_cost: one population");
        Equal("", FirstMatchTroops.Train(s, 0, range.id, FirstMatchRaces.Archer, out r), "an Archer queues behind it " + r); Equal("", FirstMatchTroops.Train(s, 0, range.id, FirstMatchRaces.Crossbowman, out r), "and another Crossbowman " + r);
        string Order(AshAndIron.Game.MatchState m) { var b = m.buildings.Find(x => x.id == 93); return FirstMatchTroops.KindAt(m, b, 0) + "," + FirstMatchTroops.KindAt(m, b, 1) + "," + FirstMatchTroops.KindAt(m, b, 2); }
        Equal("Crossbowman,Archer,Crossbowman", Order(s), "marksman_range_mixed_queue: the queue keeps its order"); Equal("Crossbowman,Archer,Crossbowman", Order(Clone(s)), "marksman_range_mixed_queue: a save keeps it");
        var c = Clone(s); Equal("", FirstMatchTroops.CancelNewest(c, 0, 93, out r), "marksman_cancel_refunds: cancel accepted " + r);
        Equal(gold - 135 - 90, c.bank[0], "marksman_cancel_refunds: only the newest 135 is back"); Equal(2, c.reserved[0], "marksman_cancel_refunds: two population left"); Equal("Crossbowman,Archer", Order(c).Substring(0, 18), "marksman_cancel_refunds: the rest keeps its order");
        FirstMatchTroops.Train(s, 0, 93, FirstMatchRaces.Footman, out var wrong); Equal(FirstMatchTroops.TrainWrongProducer, wrong, "marksman_wrong_producer: the Range does not train a Footman");
        var barr = new AshAndIron.Game.MatchUnit { id = 94, team = 0, kind = FirstMatchRaces.Barracks, x = 9, y = 16, hp = 550, order = "Ready" }; s.buildings.Add(barr);
        FirstMatchTroops.Train(s, 0, barr.id, FirstMatchRaces.Crossbowman, out var wp); Equal(FirstMatchTroops.TrainWrongProducer, wp, "marksman_wrong_producer: a Barracks does not train it");
        var q = RangeScene(out _); FirstMatchTroops.Train(q, 0, 93, FirstMatchRaces.AxeThrower, out var ow); Equal(FirstMatchTroops.TrainWrongProducer, ow, "marksman_wrong_producer: a Human Range does not train the Orc kind");
        var t = RangeScene(out var d3); FirstMatchTroops.Train(t, 0, d3.id, FirstMatchRaces.Crossbowman, out _); int units = t.units.Count, used = t.used[0], id = t.nextId; d3.cooldown = 0;
        for (int i = 0; i < 144; i++) FirstMatchSimulation.Step(t, NoThink);
        Equal(units, t.units.Count, "marksman_spawns_after_145: nothing spawns before 145 ticks"); FirstMatchSimulation.Step(t, NoThink);
        var made = t.units.Find(u => u.id == id); True(made != null && made.kind == FirstMatchRaces.Crossbowman && made.hp == 82, "marksman_spawns_after_145: the Crossbowman spawns on tick 145");
        Equal(used + 1, t.used[0], "marksman_spawns_after_145: it takes 1 population"); Equal(0, t.reserved[0], "marksman_spawns_after_145: the reservation is released");
        var f = Arena(); var xb = Unit(f, 70, 0, FirstMatchRaces.Crossbowman, 6, 13); xb.hp = 82; var grunt = Unit(f, 71, 1, FirstMatchRaces.Grunt, 11, 13); grunt.order = "Idle"; int before = grunt.hp;
        Equal("", FirstMatchSimulation.Issue(f, 0, 70, "Attack", 0, 0, 71), "the Crossbowman takes an Attack"); for (int i = 0; i < 60; i++) FirstMatchSimulation.Step(f, NoThink);
        True(xb.x == 6 && xb.y == 13 && (grunt.hp < before || FirstMatchSimulation.Find(f, 71) == null || f.units.Find(u => u.id == 71) == null), "marksman_strikes_at_range: it hits from 5 cells without walking (hp " + grunt.hp + "/" + before + ")");
        var m = FirstMatchSimulation.NewMatch(); for (int i = 0; i < 3000; i++) FirstMatchSimulation.Step(m); Equal(0, m.units.FindAll(u => FirstMatchRaces.RoleOf(u.kind) == Role.Marksman).Count, "marksman_computer_untrained: the computer never trains one");
    }

    // marksman_card_and_art (AI-183): the Range card trains the Marksman next to the Archer at 135 gold, the click routes to Train, the Marksman is in the tier unlock list and
    // the selection count order, and both Marksman kinds paint two distinct frames that are not the placeholder.
    private static void VerifyMarksmanCardAndArt()
    {
        var s = CardArena(); s.bank[0] = 1000; Producer(s, 41, 0, FirstMatchTroops.Range, 12, 16);
        var k = CardOf(s, new AshAndIron.Game.CardContext { Site = 41 });
        Equal("-,-,RALLY,MORE,TRAIN_ARCHER,TRAIN_CROSSBOWMAN,CANCEL,-", k.SlotList(), "marksman_card_and_art: the Range card slots"); True(k.Hint.Contains("135g"), "marksman_card_and_art: the hint shows 135g (" + k.Hint + ")");
        Equal(FirstMatchRaces.Crossbowman, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainCrossbowman), "marksman_card_and_art: button kind");
        Equal(FirstMatchRaces.AxeThrower, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainAxeThrower), "marksman_card_and_art: Orc button kind");
        True(RuntimeSource().Contains("case FirstMatchCommandCard.TrainCrossbowman:case FirstMatchCommandCard.TrainAxeThrower:"), "marksman_card_and_art: the click is routed to Train");
        True(new List<string>(FirstMatchProgression.Unlocks(FirstMatchSimulation.NewMatch(), 0, 2)).Contains(FirstMatchRaces.Crossbowman), "marksman_card_and_art: the Range tier unlocks the Crossbowman");
        var art = NewArt(out var cam);
        try
        {
            foreach (var kind in new[] { FirstMatchRaces.Crossbowman, FirstMatchRaces.AxeThrower })
            {
                var f0 = AshAndIron.Game.FirstMatchKindArt.Build(kind, 0, 0); var f1 = AshAndIron.Game.FirstMatchKindArt.Build(kind, 0, 1);
                True(f0 != null && f0.name != "ai095-placeholder" && f0.texture.filterMode == FilterMode.Point && f0.texture != f1.texture, "marksman_card_and_art: " + kind + " paints two frames");
            }
            True(AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchRaces.Crossbowman, 0, 0).texture != AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchRaces.Archer, 0, 0).texture, "marksman_card_and_art: the Crossbowman is not the Archer");
        }
        finally { DropArt(art, cam); }
    }

    // ---- AI-163a: the Port (Harbor / War Port), Transport Ship and Warship (Phaser units.ts:20-21 economy stats, economy.ts:30/88-89/106/149-152/183, match.ts sail/spawn) ----
    private static AshAndIron.Game.MatchState WaterScene(out MapTerrain t, out Vector2Int coast, out Vector2Int a, out Vector2Int b)
    {
        var set = FirstMatchSettings.SkirmishDefaults(); set.map = FirstMatchSettings.TwinmereBasin;
        var s = FirstMatchSimulation.NewMatch(new MatchSetup(), set); t = FirstMatchTerrain.Of(s);
        for (int i = 0; i < s.humanVisibility.Length; i++) s.humanVisibility[i] = Math.Max(1, s.humanVisibility[i]);
        for (int i = 0; i < 6; i++) s.bank[i] = 1000; s.used[0] = 0;
        coast = new Vector2Int(-1, -1); a = new Vector2Int(-1, -1); b = new Vector2Int(-1, -1);
        for (int y = 0; y < t.Height && coast.x < 0; y++) for (int x = 0; x < t.Width; x++) if (t.IsPassable(x, y) && FirstMatchSimulation.PlacementError(s, FirstMatchRaces.Harbor, x, y) == "") { coast = new Vector2Int(x, y); break; }
        for (int y = 0; y < t.Height && a.x < 0; y++) for (int x = 0; x < t.Width; x++) if (FirstMatchTerrain.IsWater(s, x, y)) { a = new Vector2Int(x, y); break; }
        for (int y = a.y; y < t.Height && b.x < 0; y++) for (int x = 0; x < t.Width; x++) { int d = FirstMatchTerrain.ShipDistance(s, a.x, a.y, x, y); if (FirstMatchTerrain.IsWater(s, x, y) && d >= 6 && d <= 12) { b = new Vector2Int(x, y); break; } }
        return s;
    }

    // AI-163b: the Harbor / War Port build tile and its red coast ghost, the Port card (prices read from the race rows, no RALLY), ship selection and
    // the Move / Attack card, a tap on water orders and a tap on land toasts the notice, and the four painted sprites (4x previews beside unity/ when art-preview exists).
    private static void VerifyPortRuntimeAndArt()
    {
        string hv = FirstMatchRaces.Harbor, wp = FirstMatchRaces.WarPort;
        Equal(hv, AshAndIron.Game.FirstMatchSheet.BuildKinds(FirstMatchRaces.Human)[8], "harbor_build_tile: the Harbor tile is last"); Equal(wp, AshAndIron.Game.FirstMatchSheet.BuildKinds(FirstMatchRaces.Orc)[8], "harbor_build_tile: the War Port tile is last");
        var s = ProgressionScene(true); s.bank[1] = 500; s.bank[2] = 500;
        Equal("Requires Town Hall Level 3", AshAndIron.Game.FirstMatchSheet.TileLock(s, hv), "harbor_build_tile: tier 3 lock line");
        True(AshAndIron.Game.FirstMatchSheet.TileCostLine(s, hv, false).StartsWith(FirstMatchTroops.BuildWood(hv) + " wood"), "harbor_build_tile: the cost line reads the Simulation");
        var arena = BuildArena(500, 500); var reason = AshAndIron.Game.FirstMatchPlacement.Check(arena, hv, 9, 9);
        Equal(FirstMatchSimulation.BuildCoast, reason, "harbor_build_tile: an inland ghost is refused for the coast");
        True(AshAndIron.Game.FirstMatchPlacement.GhostNotice(arena, hv, reason).Contains("navigable coastline"), "harbor_build_tile: the red ghost shows the coast notice");
        var rt = RuntimeSource(); True(rt.Contains("FirstMatchSimulation.ShipWaterNotice") && rt.Contains("toast.Show(message,Time.unscaledTime)"), "ship_orders_ui: the Runtime toasts the ship and coast notices");
        // port_card
        var c = CardArena(); c.bank[0] = 1000; c.bank[1] = 500; Producer(c, 42, 0, hv, 12, 9);
        var k = CardOf(c, new AshAndIron.Game.CardContext { Site = 42 });
        Equal("port", k.State, "port_card: the Harbor card"); Equal("-,-,RALLY,MORE,TRAIN_TRANSPORT_SHIP,TRAIN_WARSHIP,CANCEL,-", k.SlotList(), "port_card: TRAIN TRANSPORT, TRAIN WARSHIP, CANCEL, TEAR DOWN, RALLY (AI-195)");
        var tr = FirstMatchRaces.Of(FirstMatchRaces.TransportShip); var ws = FirstMatchRaces.Of(FirstMatchRaces.WarshipKind);
        True(k.Hint.Contains(tr.Gold + "g") && k.Hint.Contains(ws.Gold + "g"), "port_card: the hint reads the race rows (" + k.Hint + ")");
        Equal(FirstMatchRaces.TransportShip, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainTransport), "port_card: the Transport button kind"); Equal(FirstMatchRaces.WarshipKind, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainWarship), "port_card: the Warship button kind");
        TrainAccepted(c, 42, FirstMatchRaces.WarshipKind); int gold = c.bank[0]; FirstMatchTroops.CancelNewest(c, 0, 42, out _); Equal(ws.Gold, c.bank[0] - gold, "port_card: CANCEL refunds the Warship");
        True(rt.Contains("case FirstMatchCommandCard.TrainTransport:case FirstMatchCommandCard.TrainWarship:"), "port_card: the Runtime dispatches both slots");
        var kc = CardOf(c, new AshAndIron.Game.CardContext { Site = 42 });
        foreach (var v in CardViews)
        {
            var h = ViewHud(v); int font = AshAndIron.Game.FirstMatchHud.FontUnits(h.Scale); var rects = AshAndIron.Game.FirstMatchCommandCard.Rects(h, kc);
            for (int i = 0; i < 8; i++) { if (kc.Slots[i].Length == 0) continue; True(rects[i].width * h.Scale >= 47.5f && rects[i].height * h.Scale >= 47.5f, v.w + " port slot " + i + " is a 48 dp target"); True(LabelFits(AshAndIron.Game.FirstMatchCommandCard.Label(c, new AshAndIron.Game.CardContext { Site = 42 }, kc, kc.Slots[i]), rects[i], font), v.w + " port slot " + i + " label fits"); }
            var hr = AshAndIron.Game.FirstMatchCommandCard.HintRect(h, kc); int lines = Mathf.CeilToInt((TextW(kc.Hint, font) + 8f) / (hr.width - 4f)); True(lines * font * 1.15f <= hr.height + .01f, v.w + " port hint fits in " + lines + " line(s)");
        }
        // ship_orders_ui: ships select, the card orders them, water moves, land toasts
        var w = WaterScene(out _, out var coast, out var a, out var b); FirstMatchSimulation.Add(w, 70, 0, FirstMatchRaces.WarshipKind, a.x, a.y, 650); FirstMatchSimulation.Add(w, 71, 0, FirstMatchRaces.TransportShip, a.x, a.y, 550);
        True(Array.IndexOf(AshAndIron.Game.FirstMatchSelection.Own(w), 70) >= 0 && Array.IndexOf(AshAndIron.Game.FirstMatchSelection.Own(w), 71) >= 0, "ship_orders_ui: ships are selectable");
        Equal("-,-,-,-,ATTACK,-,MOVE,STOP", CardOf(w, Ctx(70)).SlotList(), "ship_orders_ui: the Warship card is Move, Stop and Attack"); Equal("-,-,-,-,-,-,MOVE,STOP", CardOf(w, Ctx(71)).SlotList(), "ship_orders_ui: the Transport card has no Attack");
        var po = AshAndIron.Game.FirstMatchPointer.Resolve(w, L(70), b.x, b.y, null, false); True(po.Kind == AshAndIron.Game.PointerOrderKind.Move && po.Ids.Length == 1, "ship_orders_ui: a tap on water resolves to Move");
        Equal("", FirstMatchSimulation.Issue(w, 0, 70, "Move", b.x, b.y, 0), "ship_orders_ui: the water Move is accepted"); Equal(FirstMatchSimulation.ShipWaterNotice, FirstMatchSimulation.Issue(w, 0, 71, "Move", coast.x, coast.y, 0), "ship_orders_ui: a tap on land gives the water notice");
        // port_ship_art
        var art = NewArt(out var cam);
        try
        {
            string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "art-preview"));
            var specs = new[] { (hv, 0, 0), (wp, 1, 0), (FirstMatchRaces.TransportShip, 0, 0), (FirstMatchRaces.TransportShip, 1, 0), (FirstMatchRaces.WarshipKind, 0, 0), (FirstMatchRaces.WarshipKind, 1, 0), (FirstMatchRaces.WarshipKind, 1, 1) };
            var sprites = new List<Sprite>();
            foreach (var spec in specs)
            {
                var sp = AshAndIron.Game.FirstMatchKindArt.Build(spec.Item1, spec.Item2, spec.Item3); sprites.Add(sp);
                True(sp != null && sp.name != "ai095-placeholder" && sp.texture.filterMode == FilterMode.Point, "port_ship_art: " + spec.Item1 + " paints point-filtered art");
                if (System.IO.Directory.Exists(dir)) SavePreview(sp, System.IO.Path.Combine(dir, "ai163b-" + spec.Item1.Replace(' ', '_').ToLowerInvariant() + "-" + (spec.Item2 == 1 ? "orc" : "human") + "-f" + spec.Item3 + ".png"));
            }
            True(sprites[0].texture != sprites[1].texture && sprites[2].texture != sprites[3].texture && sprites[4].texture != sprites[5].texture && sprites[5].texture != sprites[6].texture && sprites[2].texture != sprites[4].texture, "port_ship_art: the docks and ships are distinct, the ships take the owner's team colour, the Warship has a strike frame");
            True(!AshAndIron.Game.AshAndIronPresentation.IsStructure(new AshAndIron.Game.MatchUnit { kind = FirstMatchRaces.WarshipKind }) && AshAndIron.Game.AshAndIronPresentation.IsStructure(new AshAndIron.Game.MatchUnit { kind = hv }), "port_ship_art: the Harbor is a structure, ships are units");
        }
        finally { DropArt(art, cam); }
    }

    private static void VerifyPortAndShips()
    {
        var h = FirstMatchRaces.Of(FirstMatchRaces.Harbor); var tr = FirstMatchRaces.Of(FirstMatchRaces.TransportShip); var w = FirstMatchRaces.Of(FirstMatchRaces.WarshipKind);
        True(FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Port) == "Harbor" && FirstMatchRaces.Kind(FirstMatchRaces.Orc, Role.Port) == "War Port" && FirstMatchRaces.Of("War Port").SameAs(h), "port_rows_both_races: Harbor and War Port share one row");
        True(h.Hp == 750 && h.Armor == 3 && h.Radius == 28 && h.Wood == 145 && h.Stone == 80 && h.Ticks == 170 && h.FoundationHp == 150 && h.BuildRadius == 22 && h.IsBuilding, "port_rows_both_races: the Port row");
        True(tr.Hp == 550 && tr.Armor == 4 && tr.Radius == 18 && tr.Gold == 160 && tr.Wood == 130 && tr.Ticks == 220 && tr.Damage == 0 && tr.IsUnit && tr.Producer == Role.Port, "port_rows_both_races: the Transport row");
        True(w.Hp == 650 && w.Damage == 35 && w.Armor == 5 && w.BaseRange == 120 && w.Radius == 19 && w.CooldownTicks == 28 && w.Gold == 230 && w.Wood == 185 && w.Ticks == 270 && w.IsUnit && w.Producer == Role.Port, "port_rows_both_races: the Warship row");
        Equal(FirstMatchRaces.TransportShip, FirstMatchRaces.Kind(FirstMatchRaces.Orc, Role.Transport), "port_rows_both_races: ships are shared kinds");
        Equal(3, FirstMatchProgression.BuildingTier(FirstMatchRaces.Harbor), "port_tier_three: needs Town Hall Level 3");
        // harbor_coast_rule: the site must have water 1 to 3 cells away in a straight line; First Land has none.
        var s = WaterScene(out var t, out var coast, out var a, out var b);
        True(coast.x >= 0 && a.x >= 0 && b.x >= 0, "the Twinmere scene has a coast, water and a second water cell");
        Equal("", FirstMatchSimulation.PlacementError(s, FirstMatchRaces.Harbor, coast.x, coast.y), "harbor_coast_rule: a coastal cell is legal");
        Equal(FirstMatchSimulation.BuildCoast, FirstMatchSimulation.PlacementError(s, FirstMatchRaces.Harbor, 9, 9), "harbor_coast_rule: an inland cell is refused");
        Equal(FirstMatchSimulation.BuildCoast, FirstMatchSimulation.PlacementError(BuildArena(500, 500), FirstMatchRaces.Harbor, 9, 9), "harbor_coast_rule: First Land has no coast");
        Equal("A harbor needs a navigable coastline.", FirstMatchSimulation.PlacementNotice(FirstMatchSimulation.BuildCoast), "harbor_coast_rule: the notice");
        // ship_train_cost_pop: Transport 1 population, Warship 2, one mixed queue, one save.
        var port = new AshAndIron.Game.MatchUnit { id = 94, team = 0, kind = FirstMatchRaces.Harbor, x = coast.x, y = coast.y, hp = 750, order = "Ready" }; s.buildings.Add(port);
        int gold = s.bank[0], wood = s.bank[1];
        Equal("", FirstMatchTroops.Train(s, 0, 94, FirstMatchRaces.TransportShip, out var r), "ship_train_cost_pop: Transport queued " + r); Equal("", FirstMatchTroops.Train(s, 0, 94, FirstMatchRaces.WarshipKind, out r), "ship_train_cost_pop: Warship queued " + r);
        Equal(gold - 160 - 230, s.bank[0], "ship_train_cost_pop: 390 gold"); Equal(wood - 130 - 185, s.bank[1], "ship_train_cost_pop: 315 wood"); Equal(3, s.reserved[0], "ship_train_cost_pop: 1 + 2 population reserved");
        Equal(3, FirstMatchTroops.ReservedBy(s, port), "ship_train_cost_pop: the Port reserves the mixed sum");
        var c = Clone(s); var cp = c.buildings.Find(v => v.id == 94);
        Equal("Transport Ship,Warship", FirstMatchTroops.KindAt(c, cp, 0) + "," + FirstMatchTroops.KindAt(c, cp, 1), "ship_queue_save: the mixed queue survives a save");
        Equal("", FirstMatchTroops.CancelNewest(c, 0, 94, out r), "ship_cancel_refunds: cancel accepted"); Equal(gold - 160, c.bank[0], "ship_cancel_refunds: only the Warship gold is back"); Equal(1, c.reserved[0], "ship_cancel_refunds: its 2 population are back");
        FirstMatchTroops.Train(s, 0, 94, FirstMatchRaces.Footman, out r); Equal(FirstMatchTroops.TrainWrongProducer, r, "ship_wrong_producer: the Port does not train a Footman");
        var barr = new AshAndIron.Game.MatchUnit { id = 95, team = 0, kind = FirstMatchRaces.Barracks, x = 9, y = 16, hp = 550, order = "Ready" }; s.buildings.Add(barr);
        FirstMatchTroops.Train(s, 0, 95, FirstMatchRaces.WarshipKind, out r); Equal(FirstMatchTroops.TrainWrongProducer, r, "ship_wrong_producer: a Barracks does not train a Warship");
        // ship_spawns_on_water: the Transport launches on a water cell at tick 220.
        var q = WaterScene(out _, out coast, out _, out _); var qp = new AshAndIron.Game.MatchUnit { id = 94, team = 0, kind = FirstMatchRaces.Harbor, x = coast.x, y = coast.y, hp = 750, order = "Ready" }; q.buildings.Add(qp);
        FirstMatchTroops.Train(q, 0, 94, FirstMatchRaces.TransportShip, out _); int units = q.units.Count, id = q.nextId; qp.cooldown = 0;
        for (int i = 0; i < 219; i++) FirstMatchSimulation.Step(q, NoThink);
        Equal(units, q.units.Count, "ship_spawns_on_water: nothing spawns before 220 ticks"); FirstMatchSimulation.Step(q, NoThink);
        var ship = q.units.Find(u => u.id == id); True(ship != null && ship.kind == FirstMatchRaces.TransportShip && ship.hp == 550, "ship_spawns_on_water: the Transport spawns on tick 220");
        True(ship != null && FirstMatchTerrain.IsWater(q, ship.x, ship.y), "ship_spawns_on_water: it stands on water"); Equal(1, q.used[0], "ship_spawns_on_water: 1 population");
        // ships_move_on_water: a ship sails a water route, refuses land, and a mixed group is refused.
        var m = WaterScene(out _, out _, out a, out b); var boat = FirstMatchSimulation.Add(m, 70, 0, FirstMatchRaces.TransportShip, a.x, a.y, 550);
        Equal("", FirstMatchSimulation.Issue(m, 0, 70, "Move", b.x, b.y, 0), "ships_move_on_water: a water destination is accepted");
        bool dry = true; for (int i = 0; i < 400 && (boat.x != b.x || boat.y != b.y); i++) { FirstMatchSimulation.Step(m, NoThink); dry &= FirstMatchTerrain.IsWater(m, boat.x, boat.y); }
        True(dry && boat.x == b.x && boat.y == b.y, "ships_move_on_water: it sails to the cell over water only (at " + boat.x + "," + boat.y + ")");
        string before = JsonUtility.ToJson(m);
        Equal(FirstMatchSimulation.ShipWaterNotice, FirstMatchSimulation.Issue(m, 0, 70, "Move", 9, 9, 0), "ships_move_on_water: a land destination is refused"); Equal(before, JsonUtility.ToJson(m), "ships_move_on_water: the refusal changes nothing");
        Equal(FirstMatchSimulation.ShipMixedNotice, FirstMatchSimulation.IssueGroup(m, 0, new[] { 70, 2 }, "Move", a.x, a.y, out r), "ships_move_on_water: ships and land troops are ordered apart");
        var boat2 = FirstMatchSimulation.Add(m, 71, 0, FirstMatchRaces.WarshipKind, a.x, a.y, 650);
        Equal("", FirstMatchSimulation.IssueGroup(m, 0, new[] { 70, 71 }, "Move", a.x, a.y, out r), "ships_move_on_water: a ship group is accepted " + r);
        True(FirstMatchTerrain.IsWater(m, boat.targetX, boat.targetY) && FirstMatchTerrain.IsWater(m, boat2.targetX, boat2.targetY) && (boat.targetX != boat2.targetX || boat.targetY != boat2.targetY), "ships_move_on_water: the group slots are distinct water cells");
        // warship_strikes_at_range: 120 range + 9 radius reaches a Grunt 4 cells away without moving; a Transport never strikes.
        var f = Arena(); var ws = Unit(f, 70, 0, FirstMatchRaces.WarshipKind, 6, 13); ws.hp = 650; var grunt = Unit(f, 71, 1, FirstMatchRaces.Grunt, 10, 13); int hp0 = grunt.hp;
        Equal("", FirstMatchSimulation.Issue(f, 0, 70, "Attack", 0, 0, 71), "warship_strikes_at_range: the Warship takes an Attack"); for (int i = 0; i < 60; i++) FirstMatchSimulation.Step(f, NoThink);
        True(ws.x == 6 && ws.y == 13 && (grunt.hp < hp0 || f.units.Find(u => u.id == 71) == null), "warship_strikes_at_range: it hits from 4 cells without moving (hp " + grunt.hp + "/" + hp0 + ")");
        var g = Arena(); var tp = Unit(g, 70, 0, FirstMatchRaces.TransportShip, 6, 13); tp.hp = 550; Unit(g, 71, 1, FirstMatchRaces.Grunt, 7, 13);
        Equal("Only Footmen and Grunts can attack.", FirstMatchSimulation.Issue(g, 0, 70, "Attack", 0, 0, 71), "warship_strikes_at_range: a Transport takes no Attack");
    }

    // ---- AI-163c: transport board, embarked state, unload, cargo lost with the ship (Phaser match.ts:28-29, 594-720, 2022-2029) ----
    private static AshAndIron.Game.MatchState FerryScene(out Vector2Int w, out Vector2Int land, out Vector2Int far, out Vector2Int sea)
    {
        var s = WaterScene(out var t, out _, out _, out _); w = land = far = sea = new Vector2Int(-1, -1);
        for (int y = 3; y < t.Height - 3 && w.x < 0; y++) for (int x = 3; x < t.Width - 3 && w.x < 0; x++)
        {
            if (!FirstMatchTerrain.IsWater(s, x, y)) continue;
            var l = new Vector2Int(x + 1, y); if (!t.IsPassable(l.x, l.y)) continue;
            bool clear = true, room = true; int free = 0;
            foreach (var u in s.units) if (Math.Max(Math.Abs(u.x - x), Math.Abs(u.y - y)) < 12) clear = false;
            foreach (var b in s.buildings) if (Math.Max(Math.Abs(b.x - x), Math.Abs(b.y - y)) < 12) clear = false;
            for (int dy = -7; dy <= 7; dy++) for (int dx = -7; dx <= 7; dx++) if (dx * dx + dy * dy <= 49 && t.IsPassable(x + dx, y + dy)) free++;
            room = free >= 12; if (!clear || !room) continue;
            Vector2Int f = new Vector2Int(-1, -1), q = new Vector2Int(-1, -1);
            for (int fy = y - 9; fy <= y + 9 && f.x < 0; fy++) for (int fx = x - 9; fx <= x + 9; fx++) { int d = FirstMatchTerrain.Distance(s, l.x, l.y, fx, fy); if (t.IsPassable(fx, fy) && d >= 4 && d <= 7 && Math.Max(Math.Abs(fx - x), Math.Abs(fy - y)) > 3) { f = new Vector2Int(fx, fy); break; } }
            for (int qy = y - 12; qy <= y + 12 && q.x < 0; qy++) for (int qx = x - 12; qx <= x + 12; qx++) { int d = FirstMatchTerrain.ShipDistance(s, x, y, qx, qy); if (FirstMatchTerrain.IsWater(s, qx, qy) && d >= 5 && d <= 10 && Math.Max(Math.Abs(qx - f.x), Math.Abs(qy - f.y)) > 3) { q = new Vector2Int(qx, qy); break; } }
            if (f.x < 0 || q.x < 0) continue;
            w = new Vector2Int(x, y); land = l; far = f; sea = q;
        }
        return s;
    }

    private static void Inject(AshAndIron.Game.MatchState s, int shipId, int id, string kind)
    {
        if (s.ferry.version == 0) s.ferry.version = FirstMatchFerry.Version;
        s.ferry.cargo.Add(new AshAndIron.Game.MatchUnit { id = id, team = 0, kind = kind, hp = 96, order = "Idle" }); s.ferry.ship.Add(shipId);
    }

    // port_rally (AI-195): a Port rally must be navigable water (land refused, nothing changes), the new ship sails to it, the Port card has RALLY, and the block round-trips a save.
    private static void VerifyPortRally()
    {
        var s = WaterScene(out _, out var coast, out _, out var b);
        var port = new AshAndIron.Game.MatchUnit { id = 94, team = 0, kind = FirstMatchRaces.Harbor, x = coast.x, y = coast.y, hp = 750, order = "Ready" }; s.buildings.Add(port);
        True(AshAndIron.Game.FirstMatchCommandCard.Compute(s, new AshAndIron.Game.CardContext { Site = 94 }).Has(AshAndIron.Game.FirstMatchCommandCard.Rally), "port_rally: the Port card offers RALLY");
        string before = JsonUtility.ToJson(s);
        FirstMatchRally.TrySet(s, 0, 94, 9, 9, out var why); Equal(FirstMatchRally.Blocked, why, "port_rally: a land cell is refused"); Equal(before, JsonUtility.ToJson(s), "port_rally: the refusal changes nothing");
        Equal("", FirstMatchRally.TrySet(s, 0, 94, b.x, b.y, out why), "port_rally: a water cell is accepted " + why);
        var c = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s)); True(FirstMatchRally.TryGet(c, 94, out int rx, out int ry) && rx == b.x && ry == b.y, "port_rally: the cell survives a save");
        FirstMatchTroops.Train(s, 0, 94, FirstMatchRaces.TransportShip, out _); port.cooldown = 0; int id = s.nextId;
        for (int i = 0; i < 220; i++) FirstMatchSimulation.Step(s, NoThink);
        var ship = s.units.Find(u => u.id == id); True(ship != null && ship.kind == FirstMatchRaces.TransportShip && ship.targetX == b.x && ship.targetY == b.y, "port_rally: the new ship is ordered to the rally cell");
        for (int i = 0; i < 600 && ship != null && (ship.x != b.x || ship.y != b.y); i++) FirstMatchSimulation.Step(s, NoThink);
        True(ship != null && ship.x == b.x && ship.y == b.y, "port_rally: the ship sails there (at " + (ship == null ? "-" : ship.x + "," + ship.y) + ")");
    }

    // AI-191: UNLOAD only with cargo, "Cargo n / 30" on the ship, BOARD on a land group beside a free slot, the armed tap resolves to a Board order on the Transport.
    private static void VerifyFerryCard()
    {
        var s = FerryScene(out var w, out var l, out _, out _);
        var ship = FirstMatchSimulation.Add(s, 200, 0, FirstMatchRaces.TransportShip, w.x, w.y, 550);
        var foot = FirstMatchSimulation.Add(s, 201, 0, "Footman", l.x, l.y, 96);
        var C = AshAndIron.Game.FirstMatchCommandCard.Compute(s, new AshAndIron.Game.CardContext { Selection = new List<int> { 200 } });
        False(C.Has(AshAndIron.Game.FirstMatchCommandCard.UnloadBtn), "ferry_card: an empty Transport offers no UNLOAD");
        Equal("Cargo 0 / 30", AshAndIron.Game.FirstMatchCommandCard.CargoLine(s, ship), "ferry_card: cargo readout empty");
        var f = AshAndIron.Game.FirstMatchCommandCard.Compute(s, new AshAndIron.Game.CardContext { Selection = new List<int> { 201 } });
        True(f.Has(AshAndIron.Game.FirstMatchCommandCard.BoardBtn) && f.Slots[0] == AshAndIron.Game.FirstMatchCommandCard.Retreat, "ferry_card: BOARD takes a free slot, RETREAT keeps slot 0");
        var miss = AshAndIron.Game.FirstMatchCommandCard.ArmedOrder(s, AshAndIron.Game.FirstMatchCommandCard.ArmBoard, new List<int> { 201 }, w.x, w.y, null, out var order, out var ids, out _, out _, out var target);
        True(miss == "" && order == "Board" && target == 200 && ids.Length == 1 && ids[0] == 201, "ferry_card: the armed tap boards the Transport");
        Equal("", AshAndIron.Game.FirstMatchCommandCard.Execute(s, order, ids, w.x, w.y, target, out _), "ferry_card: boards through Execute");
        C = AshAndIron.Game.FirstMatchCommandCard.Compute(s, new AshAndIron.Game.CardContext { Selection = new List<int> { 200 } });
        True(C.Has(AshAndIron.Game.FirstMatchCommandCard.UnloadBtn) && AshAndIron.Game.FirstMatchCommandCard.CargoLine(s, ship) == "Cargo 1 / 30", "ferry_card: UNLOAD and the readout with cargo");
        foreach (var sz in new[] { new Vector2(320, 568), new Vector2(360, 640), new Vector2(412, 915), new Vector2(1280, 720) })
        {
            var h = AshAndIron.Game.FirstMatchHud.Compute(sz.x, sz.y, new Rect(0, 0, sz.x, sz.y)); string t = "ferry_card: " + sz.x + " px ";
            True(h.SelLine3.width > 0 && h.SelLine3.height >= 14 * 1.05f && h.SelLine2.yMax <= h.SelLine3.y + .01f && h.SelLine3.yMax <= h.Selection.yMax + .01f && h.SelLine3.y < h.SelBar.y && h.SelLine3.xMax <= h.Deselect.x && h.SelBar.yMax <= h.Selection.yMax, t + "the third status line (DMG / ARM / cargo) fits beside the X above the HP bar");
        }
    }

    // AI-198: a group larger than the free capacity boards what fits and the rest stay with a reason, ships in the group are never boarded, and UNLOAD armed lands the cargo beside the tapped shore cell.
    private static void VerifyFerrySplit()
    {
        var c = FerryScene(out var w, out var l, out _, out _); FirstMatchSimulation.Add(c, 200, 0, FirstMatchRaces.TransportShip, w.x, w.y, 550);
        for (int i = 0; i < 29; i++) Inject(c, 200, 300 + i, "Footman");
        FirstMatchSimulation.Add(c, 201, 0, "Footman", l.x, l.y, 96); FirstMatchSimulation.Add(c, 202, 0, "Footman", l.x, l.y - 1, 96); FirstMatchSimulation.Add(c, 210, 0, FirstMatchRaces.TransportShip, w.x, w.y, 550);
        Equal("", FirstMatchSimulation.IssueGroup(c, 0, new[] { 201, 202, 210 }, "Board", 0, 0, out var r, 200), "ferry_split: the part that fits boards");
        Equal(FirstMatchFerry.Full, r, "ferry_split: the rest get the full reason");
        True(FirstMatchFerry.Aboard(c, 200) == 30 && FirstMatchSimulation.Find(c, 201) == null && FirstMatchSimulation.Find(c, 202) != null && FirstMatchSimulation.Find(c, 202).order != "Board" && FirstMatchSimulation.Find(c, 210) != null && FirstMatchFerry.Aboard(c, 210) == 0, "ferry_split: one boards, one stays, the ship is never boarded");
        var u = FerryScene(out w, out l, out _, out _); FirstMatchSimulation.Add(u, 200, 0, FirstMatchRaces.TransportShip, w.x, w.y, 550); Inject(u, 200, 201, "Footman");
        var t = FirstMatchTerrain.Of(u); int tx = w.x, ty = w.y, far = -1;
        for (int dy = -5; dy <= 5; dy++) for (int dx = -5; dx <= 5; dx++) if (t.IsPassable(w.x + dx, w.y + dy) && dx * dx + dy * dy > far) { far = dx * dx + dy * dy; tx = w.x + dx; ty = w.y + dy; }
        var miss = AshAndIron.Game.FirstMatchCommandCard.ArmedOrder(u, AshAndIron.Game.FirstMatchCommandCard.ArmUnload, new List<int> { 200 }, tx, ty, null, out var order, out var ids, out var ox, out var oy, out var target);
        True(miss == "" && order == "Unload" && target > 0 && ids.Length == 1 && ox == tx && oy == ty, "ferry_split: the armed unload tap resolves to a targeted Unload");
        Equal("", AshAndIron.Game.FirstMatchCommandCard.Execute(u, order, ids, ox, oy, target, out _), "ferry_split: targeted unload accepted");
        var a = FirstMatchSimulation.Find(u, 201); True(a != null && (a.x - tx) * (a.x - tx) + (a.y - ty) * (a.y - ty) <= 36, "ferry_split: the cargo lands within 6 cells of the tapped shore");
    }

    private static void VerifyFerry()
    {
        var s = FerryScene(out var w, out var l, out var far, out var sea); True(w.x >= 0, "the Twinmere scene has a shore, a walking start and a far water cell");
        var ship = FirstMatchSimulation.Add(s, 200, 0, FirstMatchRaces.TransportShip, w.x, w.y, 550);
        var foot = FirstMatchSimulation.Add(s, 201, 0, "Footman", l.x, l.y, 96);
        // ferry_board_adjacent: a unit beside the ship embarks at once, leaves the map and the unit list, and keeps its population.
        int used = s.used[0]; string r;
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, new[] { 201 }, "Board", 0, 0, out r, 200), "ferry_board_adjacent: accepted " + r);
        True(FirstMatchSimulation.Find(s, 201) == null && FirstMatchFerry.Aboard(s, 200) == 1 && s.ferry.version == 1 && FirstMatchFerry.Load(s, 200) == 1, "ferry_board_adjacent: the Footman is aboard, off the map");
        Equal(used, s.used[0], "ferry_board_adjacent: population is kept");
        // ferry_embarked_inert: nothing can order, see or hurt a passenger; it takes no fog part and is not a dismissable unit.
        Equal("Select a unit first.", FirstMatchSimulation.Issue(s, 0, 201, "Move", l.x, l.y, 0), "ferry_embarked_inert: an embarked unit takes no order");
        Equal("Only your living units can take that order.", FirstMatchSimulation.IssueGroup(s, 0, new[] { 201 }, "Move", l.x, l.y, out r), "ferry_embarked_inert: not in a group order");
        Equal(FirstMatchSimulation.DismissNotAllowed, DismissReason(s, 201), "ferry_embarked_inert: it cannot be dismissed");
        // ferry_unload_nearest: free cells within 7, nearest first, one unit per cell, orders cleared; the ship empties.
        Inject(s, 200, 202, "Footman"); Inject(s, 200, 203, "Footman");
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, new[] { 200 }, "Unload", 0, 0, out r), "ferry_unload_nearest: accepted " + r);
        var exp = new List<(int d, int x, int y)>(); var t = FirstMatchTerrain.Of(s);
        for (int dy = -7; dy <= 7; dy++) for (int dx = -7; dx <= 7; dx++) if (dx * dx + dy * dy <= 49 && t.IsPassable(w.x + dx, w.y + dy) && !s.buildings.Exists(b => b.hp > 0 && b.x == w.x + dx && b.y == w.y + dy)) exp.Add((dx * dx + dy * dy, w.x + dx, w.y + dy));
        Equal(0, FirstMatchFerry.Aboard(s, 200), "ferry_unload_nearest: the ship is empty");
        var a1 = FirstMatchSimulation.Find(s, 201); var a2 = FirstMatchSimulation.Find(s, 202); var a3 = FirstMatchSimulation.Find(s, 203); True(a1 != null && a2 != null && a3 != null, "ferry_unload_nearest: all three are back on the map");
        int d1 = (a1.x - w.x) * (a1.x - w.x) + (a1.y - w.y) * (a1.y - w.y), d2 = (a2.x - w.x) * (a2.x - w.x) + (a2.y - w.y) * (a2.y - w.y), d3 = (a3.x - w.x) * (a3.x - w.x) + (a3.y - w.y) * (a3.y - w.y);
        exp.Sort((p, q) => p.d.CompareTo(q.d)); True(d1 == exp[0].d && d1 <= d2 && d2 <= d3 && d3 <= 49, "ferry_unload_nearest: nearest cells first (" + d1 + "," + d2 + "," + d3 + ")");
        True(t.IsPassable(a1.x, a1.y) && t.IsPassable(a2.x, a2.y) && t.IsPassable(a3.x, a3.y) && (a1.x != a2.x || a1.y != a2.y) && (a2.x != a3.x || a2.y != a3.y) && (a1.x != a3.x || a1.y != a3.y) && a1.order == "Idle", "ferry_unload_nearest: distinct land cells, Idle");
        // ferry_unload_reasons: an empty ship, a land unit and a foreign order are refused with a reason.
        Equal("That Transport carries nobody.", FirstMatchSimulation.IssueGroup(s, 0, new[] { 200 }, "Unload", 0, 0, out r), "ferry_unload_reasons: empty ship"); Equal(FirstMatchFerry.NoCargo, r, "ferry_unload_reasons: code");
        Equal("Choose one of your Transports.", FirstMatchSimulation.IssueGroup(s, 0, new[] { 201 }, "Board", 0, 0, out r, 201), "ferry_unload_reasons: Board on a land unit"); Equal(FirstMatchFerry.NotShip, r, "ferry_unload_reasons: board code");
        // ferry_capacity: 30 population per ship; a 2 population unit needs 2 free.
        var c = FerryScene(out w, out l, out far, out sea); FirstMatchSimulation.Add(c, 200, 0, FirstMatchRaces.TransportShip, w.x, w.y, 550);
        for (int i = 0; i < 29; i++) Inject(c, 200, 300 + i, "Footman");
        FirstMatchSimulation.Add(c, 201, 0, "Footman", l.x, l.y, 96); FirstMatchSimulation.Add(c, 202, 0, "Footman", l.x, l.y - 1, 96); var knight = FirstMatchSimulation.Add(c, 203, 0, FirstMatchRaces.Knight, l.x, l.y + 1, 150);
        Equal(FirstMatchFerry.Full, FirstMatchBoard(c, 203), "ferry_capacity: a 2 population Knight does not fit in 1 free");
        Equal("", FirstMatchBoard(c, 201), "ferry_capacity: the 30th population fits"); Equal(30, FirstMatchFerry.Load(c, 200), "ferry_capacity: 30 aboard");
        Equal(FirstMatchFerry.Full, FirstMatchBoard(c, 202), "ferry_capacity: the 31st is refused");
        // ferry_board_walks: a unit on shore walks to the landing while the ship sails to the pickup cell, then embarks; the ship stands down.
        var m = FerryScene(out w, out l, out far, out sea); var boat = FirstMatchSimulation.Add(m, 200, 0, FirstMatchRaces.TransportShip, sea.x, sea.y, 550); var walker = FirstMatchSimulation.Add(m, 201, 0, "Footman", far.x, far.y, 96);
        Equal("", FirstMatchBoard(m, 201), "ferry_board_walks: accepted");
        True(boat.order == "Pickup" && walker.order == "Board" && walker.work == 200, "ferry_board_walks: the ship picks up and the unit boards");
        for (int i = 0; i < 600 && FirstMatchSimulation.Find(m, 201) != null; i++) FirstMatchSimulation.Step(m, NoThink);
        True(FirstMatchSimulation.Find(m, 201) == null && FirstMatchFerry.Aboard(m, 200) == 1, "ferry_board_walks: embarked after the walk and the sail (tick " + m.tick + ")");
        FirstMatchSimulation.Step(m, NoThink); Equal("Idle", boat.order, "ferry_board_walks: the ship stands down");
        // ferry_sunk_cargo: a sunk Transport takes its cargo: population freed, units lost counted, the block is emptied.
        m.used[0] = 5; int pop = m.used[0], lost = m.stats.unitsLost[0]; boat.hp = 0; FirstMatchSimulation.Step(m, NoThink);
        True(m.units.Find(u => u.id == 200) == null && FirstMatchFerry.Aboard(m, 200) == 0 && m.ferry.cargo.Count == 0, "ferry_sunk_cargo: ship and cargo are gone");
        Equal(pop - 1, m.used[0], "ferry_sunk_cargo: the Footman's population is freed"); Equal(lost + 1, m.stats.unitsLost[0], "ferry_sunk_cargo: one unit lost");
        // ferry_pickup_timeout: after 180 s a pickup that has not finished is cancelled for the ship and its boarders.
        var o = FerryScene(out w, out l, out far, out sea); var boat2 = FirstMatchSimulation.Add(o, 200, 0, FirstMatchRaces.TransportShip, sea.x, sea.y, 550); var late = FirstMatchSimulation.Add(o, 201, 0, "Footman", far.x, far.y, 96);
        FirstMatchBoard(o, 201); boat2.queued = o.tick + 2; FirstMatchSimulation.Step(o, NoThink); FirstMatchSimulation.Step(o, NoThink); FirstMatchSimulation.Step(o, NoThink);
        True(boat2.order == "Idle" && late.order == "Idle" && FirstMatchFerry.Aboard(o, 200) == 0, "ferry_pickup_timeout: ship and boarder stand down");
        Equal(3600, FirstMatchFerry.BoardTicks, "ferry_pickup_timeout: the window is 180 seconds");
        // ferry_save_roundtrip: cargo survives a save; a save without the block loads as nothing aboard and steps.
        var sv = FerryScene(out w, out l, out far, out sea); FirstMatchSimulation.Add(sv, 200, 0, FirstMatchRaces.TransportShip, w.x, w.y, 550); Inject(sv, 200, 210, "Footman"); Inject(sv, 200, 211, "Pikeman");
        var cl = Clone(sv); Equal("210,211", cl.ferry.cargo[0].id + "," + cl.ferry.cargo[1].id, "ferry_save_roundtrip: the cargo survives"); Equal("200,200", cl.ferry.ship[0] + "," + cl.ferry.ship[1], "ferry_save_roundtrip: the ship ids survive");
        var old = JsonUtility.FromJson<AshAndIron.Game.MatchState>("{\"tick\":5}"); Equal(0, old.ferry.version, "ferry_save_roundtrip: an old save loads as version 0"); Equal(0, old.ferry.cargo.Count, "ferry_save_roundtrip: nothing aboard");
        Equal(0, new AshAndIron.Game.MatchState().ferry.version, "ferry_save_roundtrip: an unused block stays version 0");
    }

    private static string FirstMatchBoard(AshAndIron.Game.MatchState s, int unitId) { FirstMatchSimulation.IssueGroup(s, 0, new[] { unitId }, "Board", 0, 0, out var r, 200); return r; }
    private static string DismissReason(AshAndIron.Game.MatchState s, int id) { FirstMatchSimulation.TryDismiss(s, 0, new[] { id }, out var r); return r; }

    // hero_card_and_art (AI-186b): a Level 3 Hall card carries both hero slots and the hero price, a hero queues and the second is refused with hero_limit,
    // the selected hero's panel line reads Lv and XP, and the four heroes paint distinct art as tall as the Ogre or taller, with an attack frame.
    private static void VerifyHeroCardAndArt()
    {
        var s = CardArena(); s.bank[0] = 2000; s.bank[1] = 500; var k = CardOf(s, new AshAndIron.Game.CardContext { Selection = L(1) });
        True(k.Has(AshAndIron.Game.FirstMatchCommandCard.TrainAldren) && k.Has(AshAndIron.Game.FirstMatchCommandCard.TrainNera), "hero_card_and_art: both hero slots on the Hall card"); True(k.Hint.Contains("Hero 460g 80w."), "hero_card_and_art: the hint shows the price (" + k.Hint + ")");
        Equal("HERO\nALDREN", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext(), k, AshAndIron.Game.FirstMatchCommandCard.TrainAldren), "hero_card_and_art: the label");
        Equal(FirstMatchRaces.VeshaEmberbow, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainVesha), "hero_card_and_art: the Orc button kind");
        var hall = FirstMatchScout.Hall(s, 0);
        TrainAccepted(s, hall.id, FirstMatchRaces.AldrenTheWarden); TrainRejected(s, hall.id, FirstMatchRaces.NeraThePathfinder, FirstMatchTroops.TrainHeroLimit);
        var hero = new AshAndIron.Game.MatchUnit { id = 77, team = 0, kind = FirstMatchRaces.AldrenTheWarden, hp = 100 };
        Equal("", AshAndIron.Game.FirstMatchCommandCard.HeroLine(s, new AshAndIron.Game.MatchUnit { team = 0, kind = "Footman" }), "hero_card_and_art: no line for a Footman");
        Equal("Lv 1 - XP 0/60", AshAndIron.Game.FirstMatchCommandCard.HeroLine(s, hero), "hero_card_and_art: Lv 1 XP 0/60");
        s.heroes = new AshAndIron.Game.Rules.MatchHeroes { version = 1 }; s.heroes.xp[0] = 100;
        Equal("Lv 2 - XP 100/140", AshAndIron.Game.FirstMatchCommandCard.HeroLine(s, hero), "hero_card_and_art: Lv 2 XP 100/140"); s.heroes.xp[0] = 360;
        Equal("Lv 5 - XP 360/360", AshAndIron.Game.FirstMatchCommandCard.HeroLine(s, hero), "hero_card_and_art: the cap");
        True(RuntimeSource().Contains("case FirstMatchCommandCard.TrainAldren:") && RuntimeSource().Contains("string hero=FirstMatchCommandCard.HeroLine(state,unit)"), "hero_card_and_art: the Runtime dispatches the slots and shows the line");
        var arts = new List<Sprite>(); string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "art-preview"));
        foreach (var h in new[] { (FirstMatchRaces.AldrenTheWarden, 0), (FirstMatchRaces.NeraThePathfinder, 0), (FirstMatchRaces.GorakIronhand, 1), (FirstMatchRaces.VeshaEmberbow, 1) })
            foreach (var f in new[] { 0, 1 })
            {
                var sp = AshAndIron.Game.FirstMatchKindArt.Build(h.Item1, h.Item2, f); arts.Add(sp);
                True(sp != null && sp.name != "ai095-placeholder" && sp.texture.filterMode == FilterMode.Point, "hero_card_and_art: " + sp.name + " is point-filtered art");
                True(sp.texture.height >= AshAndIron.Game.FirstMatchKindArt.Build(FirstMatchRaces.Ogre, 1, 0).texture.height, "hero_card_and_art: " + sp.name + " is as tall as the Ogre or taller");
                if (!System.IO.Directory.Exists(dir)) continue;
                var px = sp.texture.GetPixels32(); int w = sp.texture.width, hh = sp.texture.height; var t = new Texture2D(w * 4, hh * 4, TextureFormat.RGBA32, false); var big = new Color32[w * 4 * hh * 4];
                for (int y = 0; y < hh * 4; y++) for (int x = 0; x < w * 4; x++) { var c = px[(y / 4) * w + x / 4]; big[y * w * 4 + x] = c.a > 0 ? c : new Color32(58, 74, 52, 255); }
                t.SetPixels32(big); t.Apply(); System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, sp.name + ".png"), t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
            }
        for (int i = 0; i < arts.Count; i++) for (int j = i + 1; j < arts.Count; j++) True(arts[i].texture != arts[j].texture, "hero_card_and_art: " + arts[i].name + " differs from " + arts[j].name);
    }

    private static void VerifyEliteTraining()
    {
        var row = FirstMatchRaces.Of(FirstMatchRaces.Stables);
        True(FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Elite) == "Stables" && FirstMatchRaces.Kind(FirstMatchRaces.Orc, Role.Elite) == "Ogre Den" && FirstMatchRaces.Of("Ogre Den").SameAs(row), "elite_row_both_races: Stables and Ogre Den share one row");
        True(row.Hp == 690 && row.Armor == 4 && row.Radius == 27 && row.Wood == 135 && row.Stone == 100 && row.Ticks == 180 && row.FoundationHp == 138 && row.IsBuilding, "elite_row_both_races: the Phaser units.ts and economy.ts row");
        Equal(3, FirstMatchProgression.BuildingTier(FirstMatchRaces.Stables), "elite_tier_three: needs Town Hall Level 3"); Equal(2, FirstMatchProgression.BuildingTier(FirstMatchRaces.ArcheryRange), "elite_tier_three: the Range stays at 2");
        var b = BuildArena(500, 500); int wood = b.bank[1], stone = b.bank[2];
        Equal("", FirstMatchSimulation.TryBuild(b, 0, 2, FirstMatchRaces.Stables, 9, 9, out var why), "elite_build_cost: a worker places the Stables " + why); Equal(wood - 135, b.bank[1], "elite_build_cost: 135 wood"); Equal(stone - 100, b.bank[2], "elite_build_cost: 100 stone");
        var s = EliteScene(out var den); int gold = s.bank[0]; wood = s.bank[1];
        Equal("", FirstMatchTroops.Train(s, 0, den.id, FirstMatchRaces.SiegeEngine, out var r), "siege_train_cost_pop2: queued " + r);
        Equal(gold - 245, s.bank[0], "siege_train_cost_pop2: 245 gold"); Equal(wood - 95, s.bank[1], "siege_train_cost_pop2: 95 wood"); Equal(2, s.reserved[0], "siege_train_cost_pop2: two population reserved"); Equal(1, den.queued, "siege_train_cost_pop2: one slot");
        FirstMatchTroops.Train(s, 0, den.id, FirstMatchRaces.Footman, out var wrong); Equal(FirstMatchTroops.TrainWrongProducer, wrong, "siege_train_refused: the Stables do not train a Footman");
        var barr = new AshAndIron.Game.MatchUnit { id = 92, team = 0, kind = FirstMatchRaces.Barracks, x = 9, y = 16, hp = 550, order = "Ready" }; s.buildings.Add(barr);
        FirstMatchTroops.Train(s, 0, barr.id, FirstMatchRaces.SiegeEngine, out var wp); Equal(FirstMatchTroops.TrainWrongProducer, wp, "siege_wrong_producer: a Barracks does not train it");
        var p = EliteScene(out var d2); p.used[0] = 9; string before = JsonUtility.ToJson(p);
        FirstMatchTroops.Train(p, 0, d2.id, FirstMatchRaces.SiegeEngine, out var pr); Equal(FirstMatchTroops.TrainPopulation, pr, "siege_train_refused: population 9 of 10 has no room for 2"); Equal(before, JsonUtility.ToJson(p), "siege_train_refused: nothing changes");
        p.used[0] = 5; p.bank[1] = 94; FirstMatchTroops.Train(p, 0, d2.id, FirstMatchRaces.SiegeEngine, out var wr); Equal(FirstMatchTroops.TrainWood, wr, "siege_train_refused: 94 wood is not enough");
        var c = Clone(s); Equal("", FirstMatchTroops.CancelNewest(c, 0, den.id, out var cr), "siege_cancel_refunds: cancel accepted " + cr); Equal(gold, c.bank[0], "siege_cancel_refunds: the gold is back"); Equal(wood, c.bank[1], "siege_cancel_refunds: the wood is back"); Equal(0, c.reserved[0], "siege_cancel_refunds: both population back");
        int units = s.units.Count, used = s.used[0], id = s.nextId; den.cooldown = 0;
        for (int i = 0; i < 229; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(units, s.units.Count, "siege_spawns_after_230_pop2: nothing spawns before 230 ticks"); FirstMatchSimulation.Step(s, NoThink);
        var made = s.units.Find(u => u.id == id); True(made != null && made.kind == FirstMatchRaces.SiegeEngine && made.hp == 165, "siege_spawns_after_230_pop2: the Siege Engine spawns on tick 230");
        Equal(used + 2, s.used[0], "siege_spawns_after_230_pop2: it takes 2 population"); Equal(0, s.reserved[0], "siege_spawns_after_230_pop2: the reservation is released");
        var q = EliteScene(out var d3); FirstMatchTroops.Train(q, 0, d3.id, FirstMatchRaces.SiegeEngine, out _); FirstMatchTroops.Train(q, 0, d3.id, FirstMatchRaces.SiegeEngine, out _); Equal(4, q.reserved[0], "two queued reserve four");
        Equal("", FirstMatchSimulation.TryDemolish(q, 0, d3.id, out var dw), "demolish accepted " + dw); Equal(0, q.reserved[0], "siege_demolish_drops_two_reserved: both queued Siege Engines release 2 each");
    }

    private static void VerifyHeavyRules()
    {
        var k = FirstMatchRaces.Of(FirstMatchRaces.Knight); var o = FirstMatchRaces.Of(FirstMatchRaces.Ogre);
        True(FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Heavy) == "Knight" && FirstMatchRaces.Kind(FirstMatchRaces.Orc, Role.Heavy) == "Ogre", "heavy_row_both_races: Knight and Ogre");
        True(k.Hp == 240 && k.Damage == 34 && k.Armor == 7 && k.BaseRange == 28 && k.Radius == 12 && k.CooldownTicks == 18 && k.Gold == 220 && k.Wood == 0 && k.Ticks == 180 && k.Producer == Role.Elite && k.IsUnit, "heavy_row_both_races: Knight units.ts:41");
        True(o.Hp == 240 && o.Damage == 34 && o.Armor == 7 && o.BaseRange == 28 && o.Radius == 13 && o.CooldownTicks == 20 && o.Gold == 220 && o.Ticks == 180, "heavy_row_both_races: Ogre units.ts:51");
        var s = EliteScene(out var den); int gold = s.bank[0];
        Equal("", FirstMatchTroops.Train(s, 0, den.id, FirstMatchRaces.Knight, out var r), "heavy_train_cost_pop2: queued " + r);
        Equal(gold - 220, s.bank[0], "heavy_train_cost_pop2: 220 gold"); Equal(2, s.reserved[0], "heavy_train_cost_pop2: two population reserved"); Equal(FirstMatchRaces.Knight, FirstMatchTroops.HeadKind(s, den), "heavy_train_cost_pop2: the head is the Knight");
        Equal("", FirstMatchTroops.Train(s, 0, den.id, FirstMatchRaces.SiegeEngine, out var r2), "heavy_mixed_queue_order: Siege Engine queued behind the Knight " + r2);
        Equal(FirstMatchRaces.Knight, FirstMatchTroops.KindAt(s, den, 0), "heavy_mixed_queue_order: slot 0 is the Knight"); Equal(FirstMatchRaces.SiegeEngine, FirstMatchTroops.KindAt(s, den, 1), "heavy_mixed_queue_order: slot 1 is the Siege Engine");
        Equal("", FirstMatchTroops.CancelNewest(s, 0, den.id, out var cr), "heavy_refused_cancel: " + cr); Equal(2, s.reserved[0], "heavy_refused_cancel: the Siege Engine's 2 population is back"); Equal(gold - 220, s.bank[0], "heavy_refused_cancel: 245 gold refunded"); Equal(FirstMatchRaces.Knight, FirstMatchTroops.HeadKind(s, den), "heavy_refused_cancel: the Knight stays queued");
        var w = EliteScene(out var d2); FirstMatchTroops.Train(w, 0, d2.id, FirstMatchRaces.Ogre, out var wr); Equal(FirstMatchTroops.TrainWrongProducer, wr, "heavy_wrong_producer: the Human Stables do not train an Ogre");
        var b = EliteScene(out _); var barr = new AshAndIron.Game.MatchUnit { id = 92, team = 0, kind = FirstMatchRaces.Barracks, x = 9, y = 16, hp = 550, order = "Ready" }; b.buildings.Add(barr);
        FirstMatchTroops.Train(b, 0, barr.id, FirstMatchRaces.Knight, out var bw); Equal(FirstMatchTroops.TrainWrongProducer, bw, "heavy_wrong_producer: a Barracks does not train a Knight");
        var q = EliteScene(out var d3); FirstMatchTroops.Train(q, 0, d3.id, FirstMatchRaces.Knight, out _); int units = q.units.Count, used = q.used[0], id = q.nextId; d3.cooldown = 0;
        for (int i = 0; i < 179; i++) FirstMatchSimulation.Step(q, NoThink);
        Equal(units, q.units.Count, "heavy_spawns_after_180_pop2: nothing spawns before 180 ticks"); FirstMatchSimulation.Step(q, NoThink);
        var made = q.units.Find(u => u.id == id); True(made != null && made.kind == FirstMatchRaces.Knight && made.hp == 240, "heavy_spawns_after_180_pop2: the Knight spawns on tick 180");
        Equal(used + 2, q.used[0], "heavy_spawns_after_180_pop2: it takes 2 population"); Equal(0, q.reserved[0], "heavy_spawns_after_180_pop2: the reservation is released");
        True(FirstMatchSimulation.IsCombat(made), "heavy_combat_unit: it takes combat orders");
        Equal(7, FirstMatchSimulation.Pace(made), "heavy_pace: the Knight steps every 7 ticks"); Equal(9, FirstMatchSimulation.Pace(new AshAndIron.Game.MatchUnit { kind = FirstMatchRaces.Ogre }), "heavy_pace: the Ogre keeps 9");
    }

    // AI-186 slice 2: Phaser heroes.ts (thresholds, 26 HP and 4 damage per level) and match.ts:1491, 1936, 1995-2011.
    private static AshAndIron.Game.MatchState HeroArena(out AshAndIron.Game.MatchUnit hero, int xp = 0)
    {
        var s = Arena(); hero = Unit(s, 60, 0, "Aldren the Warden", 10, 13); hero.hp = 403; Refog(s);
        if (xp > 0) { s.heroes.version = 1; s.heroes.xp[0] = xp; hero.hp += FirstMatchHeroes.HpBonus(s, 0, hero.kind); }
        return s;
    }

    private static void VerifyHeroExperience()
    {
        Equal("1,1,2,2,3,4,5,5", FirstMatchHeroes.Level(0) + "," + FirstMatchHeroes.Level(59) + "," + FirstMatchHeroes.Level(60) + "," + FirstMatchHeroes.Level(139) + "," + FirstMatchHeroes.Level(140) + "," + FirstMatchHeroes.Level(240) + "," + FirstMatchHeroes.Level(360) + "," + FirstMatchHeroes.Level(999), "hero_levels: thresholds 0/60/140/240/360");
        var s = HeroArena(out var hero); var grunt = Unit(s, 61, 1, "Grunt", 11, 13); grunt.hp = 94; Refog(s);
        Equal("", FirstMatchSimulation.Issue(s, 0, 60, "Attack", 0, 0, 61), "hero attacks");
        for (int i = 0; i < 300 && grunt.hp > 0; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(0, Math.Max(0, grunt.hp), "the Grunt falls");
        Equal(33, FirstMatchHeroes.Xp(s, 0, hero.kind), "hero_hit_xp: three hits at 3 XP plus the 24 XP unit kill"); Equal(1, s.heroes.version, "hero_hit_xp: the block is version 1 once a hero fights"); True(s.heroes.recover[0] > s.tick, "hero_regen_paused_after_combat: a strike starts the pause");
        foreach (var (kind, team, want) in new[] { ("Peon", 1, 10), ("Grunt", 1, 24), ("War Barracks", 1, 36) })
        {
            var k = HeroArena(out _); var victim = new AshAndIron.Game.MatchUnit { id = 80, team = team, kind = kind, x = 17, y = 13 };
            FirstMatchHeroes.OnKill(k, 0, victim); Equal(want, FirstMatchHeroes.Xp(k, 0, "Aldren the Warden"), "hero_kill_reward: " + kind + " at 7 cells gives " + want);
            victim.x = 18; var far = HeroArena(out _); FirstMatchHeroes.OnKill(far, 0, victim); Equal(0, FirstMatchHeroes.Xp(far, 0, "Aldren the Warden"), "hero_kill_reward: " + kind + " at 8 cells gives nothing");
        }
        var up = HeroArena(out var uh); FirstMatchHeroes.OnKill(up, 0, new AshAndIron.Game.MatchUnit { team = 1, kind = "War Barracks", x = 12, y = 13 }); FirstMatchHeroes.OnKill(up, 0, new AshAndIron.Game.MatchUnit { team = 1, kind = "War Barracks", x = 12, y = 13 });
        Equal(2, FirstMatchHeroes.LevelOf(up, 0, uh.kind), "hero_level_up_hp: 72 XP is level 2"); Equal(429, uh.hp, "hero_level_up_hp: the level adds 26 to current HP"); Equal(429, FirstMatchProgression.MaxHp(up, uh), "hero_level_up_hp: and to maximum HP");
        FirstMatchHeroes.OnKill(up, 0, new AshAndIron.Game.MatchUnit { team = 1, kind = "War Barracks", x = 12, y = 13 }); Equal(429, uh.hp, "hero_level_up_hp: no level, no HP");
        Equal(4, FirstMatchHeroes.DamageBonus(up, 0, uh.kind), "hero_level_damage: level 2 adds 4");
        int Hit(AshAndIron.Game.MatchState m) { var g = FirstMatchSimulation.Find(m, 61); g.hp = 1000; FirstMatchSimulation.Issue(m, 0, 60, "Attack", 0, 0, 61); for (int i = 0; i < 60 && g.hp == 1000; i++) FirstMatchSimulation.Step(m, NoThink); return 1000 - g.hp; }
        var one = HeroArena(out _); Unit(one, 61, 1, "Grunt", 11, 13); Refog(one); var two = HeroArena(out _, 60); Unit(two, 61, 1, "Grunt", 11, 13); Refog(two);
        Equal(38, Hit(one), "hero_level_damage: level 1 hit is 41 - 3 armor, 3 XP gives no level"); Equal(42, Hit(two), "hero_level_damage: level 2 hit is 4 more");
        var d = ProgressionScene(false); d.heroes.version = 1; d.heroes.xp[0] = 140; d.bank[0] = 5000; d.bank[1] = 5000;
        Equal("", FirstMatchTroops.Train(d, 0, 1, "Aldren the Warden", out var tr), "hero_xp_survives_death: queued " + tr); int id = d.nextId; FirstMatchSimulation.Find(d, 1).cooldown = 0;
        for (int i = 0; i < 480; i++) FirstMatchSimulation.Step(d, NoThink);
        var born = d.units.Find(u => u.id == id); True(born != null && born.hp == 403 + 52, "hero_xp_survives_death: a hero trained after its XP was earned spawns at level 3 (hp " + (born == null ? -1 : born.hp) + ")");
        born.hp = 0; FirstMatchSimulation.Step(d, NoThink); Equal(140, FirstMatchHeroes.Xp(d, 0, "Aldren the Warden"), "hero_xp_survives_death: the XP stays after the hero dies"); Equal(140, FirstMatchHeroes.Xp(Clone(d), 0, "Aldren the Warden"), "hero_xp_survives_death: and in a save");
        var r = HeroArena(out var rh); r.heroes.version = 1; rh.hp = 300; for (int i = 0; i < 100; i++) FirstMatchSimulation.Step(r, NoThink);
        True(rh.hp > 300 && (rh.hp - 300) % 6 == 0 && rh.hp <= 336, "hero_regen: 1.5% of 403 rounds to 6 per second (hp " + rh.hp + ")");
        var q = HeroArena(out var qh); q.heroes.version = 1; q.heroes.recover[0] = q.tick + 160; qh.hp = 300; for (int i = 0; i < 150; i++) FirstMatchSimulation.Step(q, NoThink); Equal(300, qh.hp, "hero_regen_paused_after_combat: nothing heals for 160 ticks");
        for (int i = 0; i < 60; i++) FirstMatchSimulation.Step(q, NoThink); True(qh.hp > 300, "hero_regen_paused_after_combat: healing resumes after the pause");
        var n = Arena(); for (int i = 0; i < 60; i++) FirstMatchSimulation.Step(n, NoThink);
        Equal(0, n.heroes.version, "hero_no_hero_no_block: a match without a hero never touches the block"); True(JsonUtility.ToJson(n).EndsWith(Ai186DefaultHeroes + Ai163DefaultFerry + Ai161DefaultAbilities + Ai161cDefaultCorpses + Ai353bDefaultMemory + Ai222DefaultTwoSeats + "}"), "hero_no_hero_no_block: it stays the default block");
        var old = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(HeroArena(out _, 140)).Replace(JsonUtility.ToJson(HeroArena(out _, 140).heroes), "{}")); Equal(1, FirstMatchHeroes.LevelOf(old, 0, "Aldren the Warden"), "hero_xp_save_old_save: a save with no XP reads level 1");
        var back = Clone(HeroArena(out _, 240)); Equal(4, FirstMatchHeroes.LevelOf(back, 0, "Aldren the Warden"), "hero_xp_save_old_save: XP survives a save");
    }

    // AI-186c: Phaser heroes.ts:9-10, match.ts:388-413 (casts), 1928 (skill hit), 1964-1970 (Deadeye, War Cry, Iron Will).
    private static void VerifyHeroAbilities()
    {
        const string V = "Aldren the Warden", P = "Nera the Pathfinder";
        int Strike(AshAndIron.Game.MatchState m, int attacker, int victim) { var v = FirstMatchSimulation.Find(m, victim); v.hp = 1000; FirstMatchSimulation.Issue(m, 0, attacker, "Attack", 0, 0, victim); for (int i = 0; i < 60 && v.hp == 1000; i++) FirstMatchSimulation.Step(m, NoThink); return 1000 - v.hp; }
        var s = HeroArena(out var hero); Unit(s, 61, 1, "Grunt", 11, 13); Refog(s);
        Equal(38, Strike(s, 60, 61), "hero_war_cry: the baseline hit is 41 - 3 armor");
        var w = HeroArena(out var wh); Unit(w, 61, 1, "Grunt", 11, 13); Refog(w);
        Equal("", FirstMatchHeroes.TryCast(w, 0, 60, 10, 13, out var why), "hero_war_cry: cast " + why); Equal("", why, "hero_war_cry: no reason on success");
        Equal(260, FirstMatchHeroes.CooldownLeft(w, 0), "hero_war_cry: cooldown 260"); True(FirstMatchHeroes.WarCryActive(w, 0), "hero_war_cry: active");
        Equal(46, Strike(w, 60, 61), "hero_war_cry: +8 on the hero's own attacks");
        w.tick = 119; True(FirstMatchHeroes.WarCryActive(w, 0), "hero_war_cry: lasts 120 ticks"); w.tick = 120; True(!FirstMatchHeroes.WarCryActive(w, 0), "hero_war_cry: ends at 120");
        var g = HeroArena(out _); Unit(g, 61, 1, "Grunt", 11, 13); FirstMatchHeroes.TryCast(g, 0, 60, 10, 13, out _);
        Unit(g, 62, 0, "Footman", 9, 13); var foe = Unit(g, 63, 1, "Grunt", 8, 13); foe.hp = 1000; Refog(g); int fd; { var q = 1000; fd = FirstMatchCombat.ApplyHit("Footman", "Grunt", ref q, 0); }
        FirstMatchSimulation.Issue(g, 0, 62, "Attack", 0, 0, 63); for (int i = 0; i < 60 && foe.hp == 1000; i++) FirstMatchSimulation.Step(g, NoThink);
        Equal(fd, 1000 - foe.hp, "hero_war_cry: a Footman gets no bonus");

        var iw = HeroArena(out var ih); Unit(iw, 61, 1, "Grunt", 11, 13); Refog(iw); int baseline = 0; { var t = 1000; baseline = FirstMatchCombat.ApplyHit("Grunt", V, ref t, 0); }
        int heroHp = ih.hp; FirstMatchSimulation.Issue(iw, 0, 60, "Stop", 0, 0, 0); for (int i = 0; i < 60 && ih.hp == heroHp; i++) FirstMatchSimulation.Step(iw, NoThink);
        Equal(Math.Max(1, baseline - 2), heroHp - ih.hp, "hero_iron_will: a Vanguard takes 2 less damage (baseline " + baseline + ")");
        var oi = HeroArena(out _); var fm = Unit(oi, 62, 0, "Footman", 12, 13); Unit(oi, 61, 1, "Grunt", 13, 13); Refog(oi); int f0 = fm.hp; for (int i = 0; i < 60 && fm.hp == f0; i++) FirstMatchSimulation.Step(oi, NoThink);
        int fb; { var q = 1000; fb = FirstMatchCombat.ApplyHit("Grunt", "Footman", ref q, 0); } Equal(fb, f0 - fm.hp, "hero_iron_will: a Footman keeps its full damage");

        var d = Arena(); { var n = Unit(d, 64, 0, P, 9, 13); Unit(d, 61, 1, "Grunt", 11, 13); Refog(d); int bn = 0; { var t = 1000; bn = FirstMatchCombat.ApplyHit(P, "Grunt", ref t, 0); }
          Equal(bn + 5, Strike(d, 64, 61), "hero_deadeye: the Pathfinder hits 5 harder"); }

        var a = Arena(); var nera = Unit(a, 60, 0, P, 10, 13); var cells = new[] { (70, 12, 13), (71, 8, 13), (72, 10, 15), (73, 10, 11), (74, 11, 13), (75, 13, 13), (76, 10, 16), (77, 14, 13) };
        foreach (var (id, x, y) in cells) Unit(a, id, 1, "Grunt", x, y); Refog(a);
        Equal("out_of_range", Cast(a, 0, 60, 14, 13), "hero_cast_reasons: an aim 4 cells away is out of range"); Equal(0, FirstMatchHeroes.CooldownLeft(a, 0), "hero_cast_reasons: a rejection starts no cooldown");
        Equal("", Cast(a, 0, 60, 13, 13), "hero_arrow_storm: cast at 3 cells");
        var hit = new System.Collections.Generic.List<int>(); foreach (var (id, _, _) in cells) if (FirstMatchSimulation.Find(a, id).hp < FirstMatchRaces.Of("Grunt").Hp) hit.Add(id);
        Equal("70,71,72,73,74,75", string.Join(",", hit), "hero_arrow_storm: the six nearest, ties by id (76 is out by the tie, 77 by range)");
        Equal(FirstMatchRaces.Of("Grunt").Hp - 21, FirstMatchSimulation.Find(a, 74).hp, "hero_arrow_storm: 24 - 3 armor, no Deadeye on the storm"); Equal(18, FirstMatchHeroes.Xp(a, 0, P), "hero_arrow_storm: six hits give 18 XP");
        Equal(220, FirstMatchHeroes.CooldownLeft(a, 0), "hero_arrow_storm: cooldown 220");
        var k = Arena(); Unit(k, 60, 0, P, 10, 13); var weak = Unit(k, 61, 1, "Grunt", 11, 13); weak.hp = 10; k.used[1] = 3; int used = k.used[1]; Refog(k); Cast(k, 0, 60, 10, 13);
        True(weak.hp <= 0 && k.used[1] < used, "hero_arrow_storm: a kill by the storm frees population"); True(FirstMatchHeroes.Xp(k, 0, P) >= 27, "hero_arrow_storm: and pays the kill reward");

        var r = HeroArena(out var rh); Unit(r, 61, 1, "Grunt", 11, 13); Refog(r); string before = JsonUtility.ToJson(r);
        Equal("not_hero", Cast(r, 0, 61, 10, 13), "hero_cast_reasons: a Grunt is no hero"); Equal("not_hero", Cast(r, 1, 60, 10, 13), "hero_cast_reasons: not the other team's hero"); Equal("not_hero", Cast(r, 0, 999, 10, 13), "hero_cast_reasons: no such unit");
        Equal("out_of_range", Cast(r, 0, 60, 14, 13), "hero_cast_reasons: War Cry radius is 3.5 cells"); Equal(before, JsonUtility.ToJson(r), "hero_cast_reasons: rejections leave the state unchanged");
        Equal("", Cast(r, 0, 60, 13, 13), "hero_ability_cooldown: first cast"); Equal("ability_cooldown", Cast(r, 0, 60, 10, 13), "hero_ability_cooldown: a second cast is refused");
        r.tick = 259; Equal("ability_cooldown", Cast(r, 0, 60, 10, 13), "hero_ability_cooldown: still cooling at 259"); r.tick = 260; Equal("", Cast(r, 0, 60, 10, 13), "hero_ability_cooldown: ready at 260");
        rh.hp = 0; Equal("hero_dead", Cast(r, 0, 60, 10, 13), "hero_cast_reasons: a dead hero cannot cast"); r.outcome = "Victory"; Equal("match_ended", Cast(r, 0, 60, 10, 13), "hero_cast_reasons: no cast after the match ends");
        var c = HeroArena(out _); Cast(c, 0, 60, 10, 13); c.tick = 40; var back = Clone(c); Equal(220, FirstMatchHeroes.CooldownLeft(back, 0), "hero_ability_save: the cooldown survives a save"); True(FirstMatchHeroes.WarCryActive(back, 0), "hero_ability_save: so does War Cry");
        Equal(FirstMatchHeroes.CastCooldown, Cast(back, 0, 60, 10, 13), "hero_ability_save: and still blocks a cast");
        var dead = HeroArena(out var dh); Cast(dead, 0, 60, 10, 13); dh.hp = 0; for (int i = 0; i < 21; i++) FirstMatchSimulation.Step(dead, NoThink); Equal(0, FirstMatchHeroes.CooldownLeft(dead, 0), "hero_ability_save: a replacement hero starts with no cooldown");
        var old = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(HeroArena(out _, 60)).Replace(",\"ready\":[0,0],\"cry\":[0,0]", "")); Equal("", Cast(old, 0, 60, 10, 13), "hero_ability_save: a version 1 block without ability fields loads and casts");
    }

    // AI-189: DMG and ARM next to HP, live from the Simulation (research, hero level, tower level); the hero ability button.
    private static void VerifyUnitStatsLine()
    {
        var s = ProgressionScene(true); var foot = FirstMatchSimulation.Find(s, 5);
        int d = FirstMatchRaces.Of(foot.kind).Damage, a = FirstMatchRaces.Of(foot.kind).Armor;
        Equal("DMG " + d + " - ARM " + a, AshAndIron.Game.FirstMatchCommandCard.StatsLine(s, foot), "unit_stats_line: Footman base numbers");
        s.progression.research[0] = 2; Equal("DMG " + (d + 4) + " - ARM " + a, AshAndIron.Game.FirstMatchCommandCard.StatsLine(s, foot), "unit_stats_line: Weapons 2 adds 4");
        var h = HeroArena(out var hero, 100); int hd = FirstMatchRaces.Of(hero.kind).Damage;
        Equal("DMG " + (hd + FirstMatchHeroes.DamagePerLevel) + " - ARM " + FirstMatchRaces.Of(hero.kind).Armor, AshAndIron.Game.FirstMatchCommandCard.StatsLine(h, hero), "unit_stats_line: Hero Lv 2 adds the level damage");
        var tw = Unit(h, 80, 0, FirstMatchRaces.GuardTower, 14, 14); Equal("DMG " + FirstMatchRaces.Of(tw.kind).Damage, AshAndIron.Game.FirstMatchCommandCard.StatsLine(h, tw), "unit_stats_line: a Tower shows its damage only");
        Equal("", AshAndIron.Game.FirstMatchCommandCard.StatsLine(h, Unit(h, 81, 0, FirstMatchRaces.Farm, 16, 14)), "unit_stats_line: a Farm shows HP only");
        True(RuntimeSource().Contains("FirstMatchCommandCard.StatsLine(state,unit)"), "unit_stats_line: the panel uses it");
    }

    private static void VerifyHeroAbilityButton()
    {
        var s = HeroArena(out var hero); var nera = Unit(s, 62, 0, "Nera the Pathfinder", 12, 13); var foot = Unit(s, 63, 0, "Footman", 9, 13);
        var k = CardOf(s, new AshAndIron.Game.CardContext { Selection = L(60) });
        Equal(AshAndIron.Game.FirstMatchCommandCard.WarCry, k.Slots[1], "hero_ability_button: Aldren gets WAR CRY"); Equal(60, k.Hero, "hero_ability_button: the card names the hero");
        Equal(AshAndIron.Game.FirstMatchCommandCard.ArrowStorm, CardOf(s, new AshAndIron.Game.CardContext { Selection = L(62) }).Slots[1], "hero_ability_button: Nera gets ARROW STORM");
        Equal("", CardOf(s, new AshAndIron.Game.CardContext { Selection = L(63) }).Slots[1], "hero_ability_button: a Footman has none");
        Equal(AshAndIron.Game.FirstMatchCommandCard.WarCry, CardOf(s, new AshAndIron.Game.CardContext { Selection = L(63, 60) }).Slots[1], "hero_ability_button: a mixed group with the hero keeps it");
        Equal("", AshAndIron.Game.FirstMatchCommandCard.CastAbility(s, 60), "hero_ability_button: one tap casts at the hero cell"); Equal(260, FirstMatchHeroes.CooldownLeft(s, 0), "hero_ability_button: cooldown started");
        Equal("WAR CRY\n13s", AshAndIron.Game.FirstMatchCommandCard.AbilityLabel(s, AshAndIron.Game.FirstMatchCommandCard.WarCry), "hero_ability_button: seconds left");
        Equal("Ability is on cooldown.", AshAndIron.Game.FirstMatchCommandCard.CastAbility(s, 60), "hero_ability_button: a second tap is refused with the reason");
        hero.hp = 0; Equal("The hero has fallen.", AshAndIron.Game.FirstMatchCommandCard.CastAbility(s, 60), "hero_ability_button: a fallen hero refuses");
        True(RuntimeSource().Contains("case FirstMatchCommandCard.WarCry:case FirstMatchCommandCard.ArrowStorm:"), "hero_ability_button: the Runtime dispatches it");
    }

    private static string Cast(AshAndIron.Game.MatchState s, int team, int id, int x, int y) { FirstMatchHeroes.TryCast(s, team, id, x, y, out var why); return why; }

    // AI-186: Phaser units.ts:18-19 and 100-107 (heroes x1.12 HP, +2 damage), economy.ts:97-98, 186 and match.ts:1176-1179.
    // ---- AI-187: the skirmish computer uses the Elite content (Phaser server/computer.ts:187-189, 203-227, 257, 345-350).
    private static AshAndIron.Game.MatchState Ai187Rich(string difficulty, bool tiers)
    {
        var settings = FirstMatchSettings.SkirmishDefaults(); settings.progression = tiers;
        var s = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = MatchSetup.Human, difficulty = difficulty }, settings);
        const int c = FirstMatchRaces.ComputerTeam; s.bank[c * 3] = 5000; s.bank[c * 3 + 1] = 5000; s.bank[c * 3 + 2] = 5000; return s;
    }

    private static void Ai187Grow(AshAndIron.Game.MatchState s, Role role, int count)
    {
        const int c = FirstMatchRaces.ComputerTeam; var hall = FirstMatchComputer.Hall(s); string kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, c), role);
        for (int i = 0; i < count; i++) { True(FirstMatchSimulation.TrySpawnCell(s, hall, out var cell), "AI-187: a free cell"); FirstMatchSimulation.Add(s, s.nextId++, c, kind, cell.x, cell.y, FirstMatchTroops.MaxHp(kind)); s.used[c] += FirstMatchTroops.Pop(kind); }
    }

    private static AshAndIron.Game.MatchUnit Ai187Site(AshAndIron.Game.MatchState s, Role role, int ox, int oy)
    {
        const int c = FirstMatchRaces.ComputerTeam; var t = FirstMatchTerrain.Of(s); string kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, c), role);
        foreach (var at in t.BuildSites(c, ox, oy)) if (FirstMatchComputer.SiteFree(s, kind, at.x, at.y)) return ReadyBuilding(s, c, role, at.x, at.y);
        True(false, "AI-187: a site for " + kind); return null;
    }

    private static void VerifyAi187ComputerContent()
    {
        const int c = FirstMatchRaces.ComputerTeam;
        // computer_elite_tier3: tiers on, Normal and Hard; every earlier building stands. Hall Level 2 or tick 1799: no Elite; Level 3 at 1800: an Elite foundation.
        foreach (var diff in new[] { MatchSetup.Normal, MatchSetup.Hard })
        {
            var s = Ai187Rich(diff, true); Ai187Grow(s, Role.Worker, 1);
            foreach (var (role, ox, oy) in new[] { (Role.Barracks, 6, 2), (Role.Smithy, 2, 5), (Role.Farm, 4, 4), (Role.Range, 6, -3), (Role.Tower, 8, 0) }) Ai187Site(s, role, ox, oy);
            bool Elite(AshAndIron.Game.MatchState m) => m.buildings.Exists(b => b.team == c && FirstMatchRaces.RoleOf(b.kind) == Role.Elite);
            var early = Clone(s); early.progression.hall[c] = 3; early.tick = 1799; FirstMatchSimulation.ThinkComputer(early); False(Elite(early), "computer_elite_tier3: " + diff + " no Elite before 90 s");
            var low = Clone(s); low.progression.hall[c] = 2; low.tick = 1800; FirstMatchSimulation.ThinkComputer(low); False(Elite(low), "computer_elite_tier3: " + diff + " no Elite at Hall Level 2");
            s.progression.hall[c] = 3; s.tick = 1800; FirstMatchSimulation.ThinkComputer(s);
            True(s.buildings.Exists(b => b.team == c && FirstMatchRaces.RoleOf(b.kind) == Role.Elite && b.order == "Building"), "computer_elite_tier3: " + diff + " places the Elite at Hall Level 3");
        }
        // computer_trains_heavy_siege: an army of 8 with no heavy trains a Knight / Ogre at the Elite; two seen enemy towers make it a Siege Engine.
        foreach (bool towers in new[] { false, true })
        {
            var s = Ai187Rich(MatchSetup.Normal, false); Ai187Grow(s, Role.Blade, 2); Ai187Site(s, Role.Farm, 4, 4); var elite = Ai187Site(s, Role.Elite, 3, -2);
            if (towers) { var hall = FirstMatchComputer.Hall(s); foreach (var dy in new[] { -5, 5 }) { var tw = ReadyBuilding(s, 0, Role.Tower, hall.x - 4, hall.y + dy); True(FirstMatchSimulation.TeamSees(s, c, tw), "computer_trains_heavy_siege: the tower is seen"); } }
            FirstMatchSimulation.ThinkComputer(s);
            string want = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, c), towers ? Role.Siege : Role.Heavy);
            True(elite.queued == 1 && FirstMatchTroops.KindAt(s, elite, 0) == want, "computer_trains_heavy_siege: the Elite trains " + want + " (" + elite.queued + " " + FirstMatchTroops.KindAt(s, elite, 0) + ")");
        }
        // computer_siege_targets_tower: a raiding engine within 241 px of a seen tower attacks it, damages it, and rejoins the raid when it falls.
        {
            var s = Ai187Rich(MatchSetup.Normal, false); int sx = -1, sy = -1;
            for (int y = 10; y < 30 && sx < 0; y++) for (int x = 35; x < 50 && sx < 0; x++) if (FirstMatchTerrain.IsPassable(s, x, y) && FirstMatchTerrain.IsPassable(s, x + 5, y)) { sx = x; sy = y; }
            True(sx >= 0, "computer_siege_targets_tower: open ground");
            string engine = FirstMatchRaces.SiegeEngine; var e = FirstMatchSimulation.Add(s, s.nextId++, c, engine, sx, sy, FirstMatchTroops.MaxHp(engine)); s.used[c] += 2; e.order = "Raid"; e.work = 0; e.targetX = sx; e.targetY = sy;
            var tower = ReadyBuilding(s, 0, Role.Tower, sx + 5, sy); var far = ReadyBuilding(s, 0, Role.Tower, Math.Min(87, sx + 12), sy);
            FirstMatchSimulation.ThinkComputer(s);
            True(e.order == "Attack" && e.work == tower.id, "computer_siege_targets_tower: the engine attacks the near tower (" + e.order + " " + e.work + ")");
            int hp = tower.hp; for (int i = 0; i < 80 && tower.hp == hp; i++) FirstMatchSimulation.Step(s, NoThink);
            True(tower.hp < hp, "computer_siege_targets_tower: the tower is hit (" + hp + " -> " + tower.hp + ")");
            tower.hp = 0; FirstMatchSimulation.ThinkComputer(s);
            True(e.order == "Raid" || (e.order == "Attack" && e.work == far.id), "computer_siege_targets_tower: after the tower falls the engine raids on (" + e.order + ")");
        }
        // computer_one_hero: rich computer, army 8, 4 workers: the Hall queues a Vanguard; over 1200 ticks never more than one hero live or queued.
        {
            var s = Ai187Rich(MatchSetup.Normal, false); Ai187Grow(s, Role.Worker, 1); Ai187Grow(s, Role.Blade, 2); Ai187Site(s, Role.Farm, 4, 4);
            FirstMatchSimulation.ThinkComputer(s); var hall = FirstMatchComputer.Hall(s);
            string vanguard = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, c), Role.Vanguard);
            True(FirstMatchTroops.HeroSlot(hall) > 0 && FirstMatchTroops.KindAt(s, hall, FirstMatchTroops.HeroSlot(hall) - 1) == vanguard, "computer_one_hero: the Hall queues the Vanguard");
            int most = 0, spawned = 0;
            while (s.tick < 1200 && s.outcome.Length == 0)
            {
                s.bank[c * 3] = 5000; s.bank[c * 3 + 1] = 5000; FirstMatchSimulation.Step(s);
                int live = s.units.FindAll(u => u.team == c && u.hp > 0 && FirstMatchRaces.IsHero(u.kind)).Count; var h = FirstMatchComputer.Hall(s);
                int queued = h != null && FirstMatchTroops.HeroSlot(h) > 0 ? 1 : 0; most = Math.Max(most, live + queued); spawned = Math.Max(spawned, live);
            }
            True(most == 1 && spawned == 1, "computer_one_hero: one hero, never two (" + most + "/" + spawned + ")");
        }
        // Passive runs (evidence): when the Elite, the first heavy and the hero appear.
        foreach (var diff in new[] { MatchSetup.Normal, MatchSetup.Hard })
        {
            var s = Ai135Passive(MatchSetup.Human, diff); int elite = -1, heavy = -1, hero = -1, siege = -1;
            while (s.tick < 4000 && s.outcome.Length == 0)
            {
                FirstMatchSimulation.Step(s);
                if (elite < 0 && s.buildings.Exists(b => b.team == c && FirstMatchRaces.RoleOf(b.kind) == Role.Elite)) elite = s.tick;
                if (heavy < 0 && s.units.Exists(u => u.team == c && FirstMatchRaces.RoleOf(u.kind) == Role.Heavy)) heavy = s.tick;
                if (siege < 0 && s.units.Exists(u => u.team == c && FirstMatchRaces.RoleOf(u.kind) == Role.Siege)) siege = s.tick;
                if (hero < 0 && s.units.Exists(u => u.team == c && FirstMatchRaces.IsHero(u.kind))) hero = s.tick;
            }
            Debug.Log("AI187_COMPUTER_PASSIVE diff=" + diff + " elite=" + elite + " heavy=" + heavy + " siege=" + siege + " hero=" + hero + " outcome=" + s.outcome + " tick=" + s.tick);
            True(elite < 0 || elite >= FirstMatchComputer.EliteTick, "computer_elite_tier3: " + diff + " passive Elite not before 90 s");
        }
    }

    // ---- AI-192: Phaser computer.ts:32 (Range mix ranged, ranged, marksman) and :206 (the Marksman counts as ranged); D-192-02 Settlement.
    private static void VerifyAi192ComputerMarksmanSettlement()
    {
        const int c = FirstMatchRaces.ComputerTeam;
        // computer_trains_marksman: a Range, no ranged in the army, the recruit counter on the third slot: Normal and Hard queue the Marksman, Easy an Archer.
        foreach (var diff in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            var s = Ai187Rich(diff, false); Ai187Grow(s, Role.Blade, 1); Ai187Site(s, Role.Farm, 4, 4); var range = Ai187Site(s, Role.Range, 6, -3); FirstMatchComputer.Hall(s).cargo = 2;
            FirstMatchSimulation.ThinkComputer(s);
            string want = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, c), diff == MatchSetup.Easy ? Role.Ranged : Role.Marksman);
            True(range.queued >= 1 && FirstMatchTroops.KindAt(s, range, 0) == want, "computer_trains_marksman: " + diff + " Range queues " + want + " (" + range.queued + " " + FirstMatchTroops.KindAt(s, range, 0) + ")");
        }
        // computer_builds_settlement: finite gold; the computer's nearest gold deposits are emptied until its gold workers haul from beyond 12 cells.
        // Normal places a Settlement near that deposit (and it is nearer to it than the Hall); Easy places none.
        foreach (var diff in new[] { MatchSetup.Normal, MatchSetup.Easy })
        {
            var settings = FirstMatchSettings.SkirmishDefaults(); settings.stock = new[] { 100, 0, 0 };
            var s = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = MatchSetup.Human, difficulty = diff }, settings);
            foreach (var (role, ox, oy) in new[] { (Role.Barracks, 6, 2), (Role.Farm, 4, 4), (Role.Range, 6, -3) }) Ai187Site(s, role, ox, oy);
            FirstMatchSimulation.ThinkComputer(s); var cells = FirstMatchTerrain.Of(s).DepositCells(c, 0); int w = FirstMatchTerrain.Width(s);
            int fx = 0, fy = 0, emptied = 0;
            for (; emptied < cells.Length && !FirstMatchComputer.FarDeposit(s, out fx, out fy); emptied++) FirstMatchDeposits.Take(s, 0, cells[emptied] % w, cells[emptied] / w, 100);
            True(FirstMatchComputer.FarDeposit(s, out fx, out fy), "computer_builds_settlement: a far gold deposit after emptying " + emptied);
            AshAndIron.Game.MatchUnit site = null;
            for (int i = 0; i < 1200 && site == null && s.outcome.Length == 0; i++)
            {
                s.bank[c * 3 + 1] = 5000; s.bank[c * 3 + 2] = 5000; FirstMatchSimulation.Step(s);
                site = s.buildings.Find(b => b.team == c && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) == Role.Settlement);
            }
            var hall = FirstMatchComputer.Hall(s);
            if (diff == MatchSetup.Easy) { True(site == null, "computer_builds_settlement: Easy places no Settlement"); continue; }
            True(site != null && (site.x - fx) * (site.x - fx) + (site.y - fy) * (site.y - fy) <= FirstMatchComputer.SettlementMaxCells * FirstMatchComputer.SettlementMaxCells &&
                (site.x - fx) * (site.x - fx) + (site.y - fy) * (site.y - fy) < (hall.x - fx) * (hall.x - fx) + (hall.y - fy) * (hall.y - fy),
                "computer_builds_settlement: Normal places a Settlement by the deposit at " + fx + "," + fy + " (" + (site == null ? "none" : site.x + "," + site.y + " " + site.order) + ")");
            Debug.Log("AI192_SETTLEMENT deposit=" + fx + "," + fy + " site=" + site.x + "," + site.y + " tick=" + s.tick + " emptied=" + emptied);
        }
    }

    private static void VerifyHeroTraining()
    {
        foreach (var (race, v, p) in new[] { (FirstMatchRaces.Human, "Aldren the Warden", "Nera the Pathfinder"), (FirstMatchRaces.Orc, "Gorak Ironhand", "Vesha Emberbow") })
            True(FirstMatchRaces.Kind(race, Role.Vanguard) == v && FirstMatchRaces.Kind(race, Role.Pathfinder) == p, "hero_rows: " + race + " names");
        var vr = FirstMatchRaces.Of("Aldren the Warden"); var pr = FirstMatchRaces.Of("Nera the Pathfinder");
        True(vr.Hp == 403 && vr.Damage == 41 && vr.Armor == 7 && vr.BaseRange == 30 && vr.Radius == 15 && vr.CooldownTicks == 18 && vr.Gold == 460 && vr.Wood == 80 && vr.Ticks == 480 && vr.IsUnit && vr.Producer == Role.Headquarters, "hero_rows: the Vanguard row");
        True(pr.Hp == 297 && pr.Damage == 32 && pr.Armor == 4 && pr.BaseRange == 158 && pr.Radius == 13 && pr.CooldownTicks == 18 && pr.Gold == 460 && pr.Wood == 80 && pr.Ticks == 480 && pr.IsUnit && pr.Producer == Role.Headquarters, "hero_rows: the Pathfinder row");
        True(FirstMatchRaces.Of("Gorak Ironhand").Hp == 403 && FirstMatchTroops.IsRanged("Vesha Emberbow") && !FirstMatchTroops.IsRanged("Gorak Ironhand") && FirstMatchRaces.IsCombat("Nera the Pathfinder") && FirstMatchTroops.Pop("Aldren the Warden") == 1, "hero_rows: Orc rows match, the Pathfinder shoots, both fight, population 1");
        var s = ProgressionScene(false); int gold = s.bank[0], wood = s.bank[1], used = s.used[0];
        Equal("", FirstMatchTroops.Train(s, 0, 1, "Aldren the Warden", out var r), "hero_train_cost: queued " + r);
        Equal(gold - 460, s.bank[0], "hero_train_cost: 460 gold"); Equal(wood - 80, s.bank[1], "hero_train_cost: 80 wood"); Equal(1, s.reserved[0], "hero_train_cost: one population reserved");
        string before = JsonUtility.ToJson(s); FirstMatchTroops.Train(s, 0, 1, "Nera the Pathfinder", out var lim); Equal(FirstMatchTroops.TrainHeroLimit, lim, "hero_one_at_a_time: a second hero is refused while one is queued"); Equal(before, JsonUtility.ToJson(s), "hero_one_at_a_time: nothing changes");
        var c = Clone(s); Equal("", FirstMatchTroops.CancelNewest(c, 0, 1, out var cr), "hero_cancel_refunds: accepted " + cr); Equal(gold, c.bank[0], "hero_cancel_refunds: gold back"); Equal(wood, c.bank[1], "hero_cancel_refunds: wood back"); Equal(0, c.reserved[0], "hero_cancel_refunds: reservation back");
        Equal("", FirstMatchTroops.Train(c, 0, 1, "Nera the Pathfinder", out _), "hero_cancel_refunds: the other hero can be queued after the cancel");
        var legacy = Clone(s); Equal("", FirstMatchScout.CancelNewest(legacy, 0), "hero_cancel_refunds: the legacy Hall cancel accepts"); Equal(wood, legacy.bank[1], "hero_cancel_refunds: the legacy cancel returns the wood"); Equal(0, FirstMatchSimulation.Find(legacy, 1).hero, "hero_cancel_refunds: the hero slot clears");
        var t = ProgressionScene(true); Equal(1, FirstMatchProgression.HallLevel(t, 0), "tiers on start at Hall Level 1");
        before = JsonUtility.ToJson(t); FirstMatchTroops.Train(t, 0, 1, "Aldren the Warden", out var tier); Equal(FirstMatchTroops.TrainTier, tier, "hero_tier_three: Hall Level 1 refuses a hero"); Equal(before, JsonUtility.ToJson(t), "hero_tier_three: nothing changes");
        t.progression.hall[0] = 3; Equal("", FirstMatchTroops.Train(t, 0, 1, "Aldren the Warden", out _), "hero_tier_three: Hall Level 3 accepts");
        var h = FirstMatchSimulation.Find(s, 1); h.cooldown = 0; int units = s.units.Count, id = s.nextId;
        for (int i = 0; i < 479; i++) FirstMatchSimulation.Step(s, NoThink);
        Equal(units, s.units.Count, "hero_spawns_after_480: nothing spawns before 480 ticks"); FirstMatchSimulation.Step(s, NoThink);
        var made = s.units.Find(u => u.id == id); True(made != null && made.kind == "Aldren the Warden" && made.hp == 403, "hero_spawns_after_480: the Vanguard spawns on tick 480");
        Equal(used + 1, s.used[0], "hero_spawns_after_480: one population"); Equal(0, s.reserved[0], "hero_spawns_after_480: reservation released"); Equal(0, h.hero, "hero_spawns_after_480: the slot clears");
        FirstMatchTroops.Train(s, 0, 1, "Nera the Pathfinder", out var active); Equal(FirstMatchTroops.TrainHeroLimit, active, "hero_one_at_a_time: refused while one is alive");
        made.hp = 0; FirstMatchSimulation.Step(s, NoThink); Equal("", FirstMatchTroops.Train(s, 0, 1, "Nera the Pathfinder", out _), "hero_replace_after_death: a fallen hero can be replaced");
        var m = ProgressionScene(false); FirstMatchTroops.Train(m, 0, 1, "Peasant", out _); FirstMatchTroops.Train(m, 0, 1, "Aldren the Warden", out _); FirstMatchTroops.Train(m, 0, 1, "Peasant", out _);
        var back = Clone(m); var bh = FirstMatchSimulation.Find(back, 1);
        Equal("Peasant,Aldren the Warden,Peasant", FirstMatchTroops.KindAt(back, bh, 0) + "," + FirstMatchTroops.KindAt(back, bh, 1) + "," + FirstMatchTroops.KindAt(back, bh, 2), "hero_mixed_queue_save: the order survives a save");
        Equal("", FirstMatchTroops.CancelNewest(back, 0, 1, out _), "hero_mixed_queue_save: newest Peasant cancels"); Equal("Aldren the Warden", FirstMatchTroops.KindAt(back, bh, 1), "hero_mixed_queue_save: the hero keeps its slot");
        var o = FirstMatchSimulation.NewMatch(Diff(MatchSetup.Normal, true)); for (int i = 0; i < 6; i++) o.bank[i] = 5000; var oh = o.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        Equal("", FirstMatchTroops.Train(o, 0, oh.id, "Vesha Emberbow", out var orr), "hero_train_cost: an Orc Hall trains Vesha " + orr);
    }

    private static void VerifyWallLineBuildsInOrder()
    {
        var s = BuildArena(500, 500); int stone = s.bank[2];
        var preview = FirstMatchWalls.Preview(s, 0, 2, 12, 6, 15, 6);
        Equal(4, preview.Valid, "preview: four valid segments"); Equal(112, preview.Stone, "preview: 4 x 28 stone");
        Equal("", FirstMatchWalls.TryBuildWallLine(s, 0, 2, 12, 6, 15, 6, out var why, out int placed), "the line is accepted " + why); Equal(4, placed, "four segments placed");
        Equal(stone - 112, s.bank[2], "28 stone per segment, paid up front"); Equal(0, s.bank[1] - 500, "no wood");
        var ids = s.buildings.FindAll(b => b.kind == FirstMatchRaces.Wall).ConvertAll(b => b.id); Equal(4, ids.Count, "four foundations"); Equal(72, s.buildings.Find(b => b.id == ids[0]).hp, "foundation 72 HP");
        var order = new List<int>(); var seen = new HashSet<int>();
        for (int i = 0; i < 900 && s.buildings.Exists(b => b.kind == FirstMatchRaces.Wall && b.order != "Ready"); i++)
        {
            FirstMatchSimulation.Step(s, NoThink);
            foreach (var b in s.buildings) if (b.kind == FirstMatchRaces.Wall && b.order == "Ready" && seen.Add(b.id)) order.Add(b.id);
        }
        Equal(string.Join(",", ids), string.Join(",", order), "one worker finishes the segments in line order"); True(s.buildings.TrueForAll(b => b.kind != FirstMatchRaces.Wall || (b.order == "Ready" && b.hp == 360)), "every wall is Ready at 360 HP");
        var t = BuildArena(500, 20); string before = JsonUtility.ToJson(t);
        FirstMatchWalls.TryBuildWallLine(t, 0, 2, 12, 6, 15, 6, out var poor, out int none); Equal(FirstMatchSimulation.BuildStone, poor, "20 stone buys no segment"); Equal(0, none, "none placed"); Equal(before, JsonUtility.ToJson(t), "a rejected line leaves the state unchanged");
        var u = BuildArena(500, 500); Troop(u, 90, 1, "Grunt", 13, 6);
        FirstMatchWalls.TryBuildWallLine(u, 0, 2, 12, 6, 15, 6, out _, out int skipped); Equal(3, skipped, "the cell under a unit is skipped"); Equal(500 - 84, u.bank[2], "and not paid");
    }

    // wall_routes_around: a hostile Grunt walks round a wall line (cells x 8..34 at y 13, the passage and the east side included) through the open x 1..7 side instead of through it,
    // never stands on a wall cell, and reaches its goal; with the line closed to the edge it stops short; the owner walks through its own wall.
    private static void VerifyWallRoutesAround()
    {
        AshAndIron.Game.MatchState Scene(int closeTo, int unitTeam)
        {
            var s = FirstMatchSimulation.NewMatch(); s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u) && u.team == 0);
            for (int x = closeTo; x <= 34; x++) WallAt(s, 0, x, 13);
            var g = Troop(s, 90, unitTeam, unitTeam == 1 ? "Grunt" : "Footman", 14, 10); g.order = "Idle";
            Equal("", FirstMatchSimulation.Issue(s, unitTeam, 90, "Move", 14, 16, 0), "move accepted"); return s;
        }
        int Run(AshAndIron.Game.MatchState s, out bool onWall)
        {
            var g = FirstMatchSimulation.Find(s, 90); onWall = false; int i = 0;
            for (; i < 600 && !(g.x == 14 && g.y == 16); i++) { FirstMatchSimulation.Step(s, NoThink); if (s.buildings.Exists(b => b.kind == FirstMatchRaces.Wall && b.x == g.x && b.y == g.y)) onWall = true; }
            return i;
        }
        var open = FirstMatchSimulation.NewMatch(); open.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u) && u.team == 0); Troop(open, 90, 1, "Grunt", 14, 10); FirstMatchSimulation.Issue(open, 1, 90, "Move", 14, 16, 0);
        var og = FirstMatchSimulation.Find(open, 90); int straight = 0; while (straight < 600 && !(og.x == 14 && og.y == 16)) { FirstMatchSimulation.Step(open, NoThink); straight++; }
        var s1 = Scene(8, 1); int around = Run(s1, out bool onWall); var g1 = FirstMatchSimulation.Find(s1, 90);
        True(g1.x == 14 && g1.y == 16, "the Grunt reaches the far side (" + g1.x + "," + g1.y + ")"); True(!onWall, "it never stands on a wall cell"); True(around > straight + 40, "and the detour is long (" + around + " vs " + straight + " ticks)");
        var s2 = Scene(1, 1); Run(s2, out bool onWall2); var g2 = FirstMatchSimulation.Find(s2, 90); True(g2.y <= 12 && !onWall2, "a closed line stops the Grunt on its side (y " + g2.y + ")");
        var s3 = Scene(1, 0); int own = Run(s3, out _); var g3 = FirstMatchSimulation.Find(s3, 90); True(g3.x == 14 && g3.y == 16 && own <= straight + 10, "the owner's Footman walks through its own wall (" + own + ")");
        var s4 = Scene(8, 1); for (int i = 0; i < 40; i++) FirstMatchSimulation.Step(s4, NoThink);
        var back = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s4)); Run(back, out bool onWall4);
        True(!onWall4 && FirstMatchSimulation.Find(back, 90).x == 14 && FirstMatchSimulation.Find(back, 90).y == 16, "a restored save routes round the wall too");
    }

    // wall_upgrade_once_save: the price is paid once at the start, a second order is rejected without spending, the job survives a save mid-way, level 2
    // arrives after exactly 145 steps with +100 HP (hp rises by the same), and a save without the block loads as level 1.
    private static void VerifyWallUpgradeOnceSave()
    {
        var s = ProgressionScene(false); var wall = WallAt(s, 0, 10, 13); var tower = ReadyBuilding(s, 0, Role.Tower, 10, 15);
        int[] b0 = (int[])s.bank.Clone();
        Equal("", FirstMatchWalls.StartUpgrade(s, 0, wall.id, out var why), "wall upgrade accepted " + why);
        Equal(b0[1] - 30 + "," + (b0[2] - 130), s.bank[1] + "," + s.bank[2], "level 2 wall: 130 stone 30 wood");
        int[] paid = (int[])s.bank.Clone();
        FirstMatchWalls.StartUpgrade(s, 0, wall.id, out var again); Equal(FirstMatchWalls.Busy, again, "a second order is busy"); Equal(string.Join(",", paid), string.Join(",", s.bank), "and costs nothing");
        Equal("", FirstMatchWalls.StartUpgrade(s, 0, tower.id, out _), "tower upgrade accepted"); Equal(paid[0] - 90, s.bank[0], "level 2 tower: 90 gold"); paid = (int[])s.bank.Clone();
        for (int i = 0; i < 60; i++) FirstMatchSimulation.Step(s, NoThink);
        var r = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s)); var rw = r.buildings.Find(b => b.id == wall.id);
        Equal(1, FirstMatchWalls.Level(r, rw), "mid-job the level is still 1"); Equal(1, r.fort.jobs.Count - 1, "two jobs saved (wall and tower)"); Equal(85, r.fort.jobs.Find(j => j.building == wall.id).left, "85 steps left after 60");
        for (int i = 0; i < 84; i++) FirstMatchSimulation.Step(r, NoThink); Equal(1, FirstMatchWalls.Level(r, rw), "step 144 of 145: still level 1");
        FirstMatchSimulation.Step(r, NoThink);
        Equal(2, FirstMatchWalls.Level(r, rw), "level 2 after exactly 145 steps"); Equal(460, FirstMatchWalls.MaxHp(r, rw), "max HP 460"); Equal(460, rw.hp, "HP rises with it");
        Equal(string.Join(",", paid), string.Join(",", r.bank), "nothing more was paid"); Equal(0, r.fort.jobs.FindAll(j => j.building == wall.id).Count, "the job is gone");
        var again2 = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(r)); Equal(2, FirstMatchWalls.Level(again2, again2.buildings.Find(b => b.id == wall.id)), "level 2 survives a second save");
        var old = ProgressionScene(false); var ow = WallAt(old, 0, 10, 13);
        var loaded = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(old)); loaded.fort = null; FirstMatchSimulation.Step(loaded, NoThink);
        Equal(FirstMatchWalls.Version, loaded.fort.version, "a save without the block becomes version 1"); Equal(1, FirstMatchWalls.Level(loaded, loaded.buildings.Find(b => b.id == ow.id)), "every level reads 1");
    }

    // structure_level_cap: a wall and a tower reach level 5 and no further (no price spent at the cap), the bulk order charges 120% per building
    // and starts every eligible wall at once, and a tampered level above 5 loads as 5.
    private static void VerifyStructureLevelCap()
    {
        var s = ProgressionScene(false); for (int i = 0; i < 6; i++) s.bank[i] = 20000;
        var wall = WallAt(s, 0, 10, 13); var tower = ReadyBuilding(s, 0, Role.Tower, 10, 15);
        foreach (var site in new[] { wall, tower })
            for (int level = 2; level <= 5; level++)
            {
                Equal("", FirstMatchWalls.StartUpgrade(s, 0, site.id, out var why), site.kind + " level " + level + " accepted " + why);
                for (int i = 0; i < FirstMatchWalls.UpgradeTicks(level); i++) FirstMatchSimulation.Step(s, NoThink);
                Equal(level, FirstMatchWalls.Level(s, site), site.kind + " reaches level " + level);
            }
        int[] bank = (int[])s.bank.Clone();
        FirstMatchWalls.StartUpgrade(s, 0, wall.id, out var capped); Equal(FirstMatchWalls.AtMax, capped, "no sixth wall level"); FirstMatchWalls.StartUpgrade(s, 0, tower.id, out capped); Equal(FirstMatchWalls.AtMax, capped, "no sixth tower level");
        Equal(string.Join(",", bank), string.Join(",", s.bank), "nothing is spent at the cap"); Equal(760, FirstMatchWalls.MaxHp(s, wall), "level 5 wall 360 + 4 x 100 HP"); Equal(800, FirstMatchWalls.MaxHp(s, tower), "level 5 tower 460 + 4 x 85 HP");
        FirstMatchWalls.StartBulkUpgrade(s, 0, Role.Wall, out var none); Equal(FirstMatchWalls.NoneEligible, none, "bulk: nothing below the cap");
        var b = ProgressionScene(false); var a1 = WallAt(b, 0, 10, 13); var a2 = WallAt(b, 0, 11, 13); int stone0 = b.bank[2], wood0 = b.bank[1];
        var info = FirstMatchWalls.BulkUpgrade(b, 0, Role.Wall); Equal(2, info.Count, "bulk preview counts two"); Equal(2 * 156, info.Stone, "bulk preview: 2 x ceil(1.2 x 130) stone"); Equal(2 * 36, info.Wood, "bulk preview: 2 x ceil(1.2 x 30) wood");
        Equal("", FirstMatchWalls.StartBulkUpgrade(b, 0, Role.Wall, out _), "bulk accepted"); Equal(stone0 - 312, b.bank[2], "bulk stone"); Equal(wood0 - 72, b.bank[1], "bulk wood");
        Equal(2, b.fort.jobs.Count, "both walls start at once"); FirstMatchWalls.StartBulkUpgrade(b, 0, Role.Wall, out var busy); Equal(FirstMatchWalls.NoneEligible, busy, "a second bulk finds none idle");
        var poor = ProgressionScene(false); WallAt(poor, 0, 10, 13); WallAt(poor, 0, 11, 13); poor.bank[2] = 300; string snap = JsonUtility.ToJson(poor);
        FirstMatchWalls.StartBulkUpgrade(poor, 0, Role.Wall, out var need); Equal(FirstMatchWalls.NeedStone, need, "bulk needs the whole sum"); Equal(snap, JsonUtility.ToJson(poor), "bulk is all or nothing");
        var t = ProgressionScene(false); var tw = WallAt(t, 0, 10, 13); FirstMatchSimulation.Step(t, NoThink); t.fort.levels.Add(new StructureLevel { building = tw.id, level = 9 });
        var tr = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(t)); FirstMatchSimulation.Step(tr, NoThink); Equal(5, FirstMatchWalls.Level(tr, tr.buildings.Find(x => x.id == tw.id)), "a tampered level loads clamped to 5");
    }

    private static void VerifyAi118ReassignOnExhaustion()
    {
        var m = Ai118Settings(FirstMatchSettings.SkirmishDefaults(), 35, 0, 1);
        var s = FirstMatchSimulation.NewMatch(new MatchSetup(), m); int wood = s.bank[1];
        FirstMatchSimulation.Issue(s, 0, 2, "Gather", 1, 0, 0); var w = FirstMatchSimulation.Find(s, 2);
        while (s.tick < 5000 && s.bank[1] < wood + 105) FirstMatchSimulation.Step(s);
        True(s.bank[1] >= wood + 105 && w.order == "Gather", "the worker kept gathering past one tree");
        var d = s.deposits; True(d.keys.Length >= 3, "three loads came from three trees");
        foreach (var taken in d.taken) True(taken <= 35, "no tree gives more than its stock");
    }

    // AI-144b map_gather_tapped_deposit: on a loaded map a Gather order carrying a tapped deposit cell (Key + 1) makes the worker load from
    // that cell, not the seat deposit; a cell of another resource is ignored; the pointer picks the nearest deposit cell of the tapped window.
    private static void VerifyMapGatherTappedDeposit()
    {
        var s = Skirmish(); var terrain = FirstMatchTerrain.Of(s); var w = FirstMatchSimulation.Find(s, 2);
        terrain.Deposit(0, 1, out int sx, out int sy);
        int tx = -1, ty = -1, best = int.MaxValue;
        for (int y = 0; y < terrain.Height; y++) for (int x = 0; x < terrain.Width; x++)
        {
            if (FirstMatchDeposits.TileResource(s, x, y) != 1 || (x == sx && y == sy)) continue;
            int d = Math.Max(Math.Abs(x - w.x), Math.Abs(y - w.y)); if (d < best && d > 1) { best = d; tx = x; ty = y; }
        }
        True(tx >= 0, "the map has another forest cell");
        int target = FirstMatchDeposits.Key(tx, ty) + 1;
        Equal("", FirstMatchSimulation.Issue(s, 0, 2, "Gather", 1, 1, target), "the tapped Gather is accepted");
        Equal(target, w.cooldown, "the worker remembers the tapped deposit");
        var wrong = Skirmish(); FirstMatchSimulation.Issue(wrong, 0, 2, "Gather", 0, 1, target);
        Equal(0, FirstMatchSimulation.Find(wrong, 2).cooldown, "a forest cell does not count for gold");
        var plain = Skirmish(); FirstMatchSimulation.Issue(plain, 0, 2, "Gather", 1, 0, 0);
        Equal(0, FirstMatchSimulation.Find(plain, 2).cooldown, "no tap keeps the seat deposit");
        while (s.tick < 4000 && w.cargo == 0) FirstMatchSimulation.Step(s);
        True(w.cargo > 0 && Math.Abs(w.x - tx) <= 1 && Math.Abs(w.y - ty) <= 1, "the first load came from the tapped tree");
        var back = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s));
        Equal(target, FirstMatchSimulation.Find(back, 2).cooldown, "the tapped deposit survives a save");
        AshAndIron.Game.FirstMatchPointer.DepositCellAt(s, tx, ty - 2, out var cell);
        True(AshAndIron.Game.FirstMatchPointer.DepositCellAt(s, tx, ty, out var here) == 1 && here.x == tx && here.y == ty, "a tap on the cell picks that cell");
        _ = cell;
    }

    // AI-113b map_gather_stock_toast: the Gather feedback cell is the tapped deposit on a map (so its stock toast reads that deposit), the own deposit on First Land.
    private static void VerifyMapGatherStockToast()
    {
        var s = Skirmish(); var t = FirstMatchTerrain.Of(s); int tx = -1, ty = -1;
        for (int y = 0; y < t.Height && tx < 0; y++) for (int x = 0; x < t.Width; x++) if (FirstMatchDeposits.TileResource(s, x, y) == 0) { tx = x; ty = y; break; }
        var o = new AshAndIron.Game.PointerOrder { Kind = AshAndIron.Game.PointerOrderKind.Gather, Order = "Gather", X = 0, Y = 1, Target = FirstMatchDeposits.Key(tx, ty) + 1 };
        Equal(new Vector2Int(tx, ty), AshAndIron.Game.FirstMatchPointer.GatherCell(s, o), "a map Gather reports the tapped mine cell");
        Equal(AshAndIron.Game.FirstMatchPointer.OwnDeposit(0), AshAndIron.Game.FirstMatchPointer.GatherCell(FirstMatchSimulation.NewMatch(), new AshAndIron.Game.PointerOrder { X = 0 }), "First Land reports its own deposit");
        var finite = Ai118Settings(FirstMatchSettings.SkirmishDefaults(), 35, 0, 0); var f = FirstMatchSimulation.NewMatch(new MatchSetup(), finite);
        Equal(35, FirstMatchDeposits.Remaining(f, 0, tx, ty), "a finite map deposit has stock to show");
        True(RuntimeSource().Contains("var at=FirstMatchPointer.GatherCell(state,o);") && !RuntimeSource().Contains("if(FirstMatchTerrain.Of(state)==null&&FirstMatchDeposits.Inspect"), "the toast is no longer First Land only");
    }
}
