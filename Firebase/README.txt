Jumpberry - Firebase Remote Config

Blokki Pop is a read-only reference; its Firebase configuration is not copied.
SDK: Firebase Core + Remote Config 14.2.0, EDM4U 1.2.190. The Remote Config package also includes the native Android Firebase Analytics dependency.

SETUP
1. Create a separate Firebase project for Jumpberry.
2. Register the Android app com.bavien.jumpberry.
3. Save its google-services.json at Assets/google-services.json.
4. Set Expected Project Id in Assets/_Project/Settings/FirebaseRemoteConfigSettings.asset.
5. Open Firebase Console > DevOps & Engagement > Remote Config.
6. Import Firebase/remote-config-template.json and review/publish the parameters.
7. In Unity run Tools > Jumpberry > Firebase > Validate Local Setup.
8. Test a development Android build, then fetch values and re-enter a level.

EDITABLE DEFAULTS
Chapter 1 movement: Assets/_Project/Settings/Chapter1PlayerSettings.asset.
Chapter 2 movement and double jump: Assets/_Project/Settings/Chapter2PlayerSettings.asset.
Controls: Assets/_Project/Prefabs/UI/GameplayUI.prefab > Gameplay HUD > Device Safe Area > Touch Controls.
Manager: FirebaseManager is an authored prefab instance in Home and every playable scene.
Only one instance persists in Play Mode. It is visible outside Play Mode in each scene.

REMOTE PARAMETERS
jumpberry_remote_enabled: false makes new level instances use Inspector defaults.
ch1_move_speed: 0.1..5; ch1_jump_speed: 1..12; ch1_acceleration: 1..100.
ch1_left_button_scale / ch1_right_button_scale / ch1_jump_button_scale: 0.5..1.5 (1 = original prefab).
For each button, _offset_x and _offset_y: -150..150 Canvas units relative to the prefab (0 = original).
UI position X increases rightwards; Y increases upwards.
Invalid or missing numeric parameters use the Inspector default for that parameter.
Removing a server key restores its local default after a successful fetch and level re-entry.

LOADING
Network requests never block gameplay. Firebase keeps its activated/fetched cache across launches.
A valid cached config is used when offline; a first offline launch uses local defaults.
A fetch or real-time update prepares a new snapshot. Existing Players and buttons do not change mid-level.
Enter/restart a level to apply newly available values. Chapter 2 uses its own settings. Only ch2_allow_double_jump is remotely overridden; Chapter 1 keys never affect Chapter 2.
Unity Play Mode defaults to local Chapter1PlayerSettings / Chapter2PlayerSettings and the authored UI prefabs (Fetch In Editor is off). Enable Fetch In Editor in Assets/_Project/Settings/FirebaseRemoteConfigSettings.asset only for cloud tests. Its interval is 60 seconds; Android/iOS use 12 hours plus real-time publishes.
Use FirebaseManager's Fetch Now button in Play Mode for explicit testing (may be throttled by Firebase).
Export a fresh template from the Settings Inspector if local movement defaults change.

RELEASE
Build guard checks that google-services.json belongs to Jumpberry, not Blokki Pop.
Before distributing the Firebase-enabled build, update the privacy policy and Google Play Data safety for Firebase Remote Config and its Firebase Installations dependency.
The native Android Firebase Analytics dependency uses its default collection settings. Include it when reviewing Data safety and the privacy policy.
No live-fetch success is claimed until the real registration file and server values are tested.

Sources:
https://firebase.google.com/docs/remote-config/unity/get-started
https://firebase.google.com/docs/remote-config/loading
https://developers.google.com/unity/archive

CHAPTER 1 MOVEMENT AND JUMP SETTINGS
Unity: Project > Assets > _Project > Settings > Chapter1PlayerSettings.
All six Chapter 1 scenes reference this one asset. Changes are editable outside Play Mode.
Allow Double Jump=false, Allow Wall Jump=false and Auto Run=false are the authored defaults.
A valid published Firebase value overrides the matching Inspector setting when a new level starts.
Missing/invalid cloud values fall back to the Inspector. jumpberry_remote_enabled=false uses local defaults.
The new parameters require a new installed game build; version 0.1.2 does not read these keys.
Add only the new keys in Firebase if you want to retain current cloud tuning. Uploading a full template replaces the template.

Firebase key                         Type     Default   Allowed
ch1_allow_double_jump                BOOLEAN  false
ch1_allow_wall_jump                  BOOLEAN  false
ch1_auto_run                         BOOLEAN  false
ch1_gravity_scale                    NUMBER   2.2       0.1..10
ch1_max_fall_speed                   NUMBER   7         0.1..30
ch1_jump_buffer_seconds              NUMBER   0.12      0..0.5
ch1_coyote_time_seconds              NUMBER   0.1       0..0.5
ch1_jump_cut_multiplier              NUMBER   0.5       0..1
ch1_wall_jump_push_speed             NUMBER   2.2       0..10
ch1_wall_jump_lock_seconds           NUMBER   0.16      0..1
ch1_wall_slide_speed                 NUMBER   0.9       0..10
ch1_wall_slide_gravity_scale         NUMBER   0         0..10

Wall Jump controls both wall sliding and the wall kick. Double Jump permits one extra mid-air jump.
Auto Run automatically moves right. Jump Cut Multiplier controls remaining upward speed when releasing Jump.
Coyote Time permits a short late jump after leaving a ledge. Jump Buffer remembers a press shortly before landing.
To slow a full held jump while preserving its approximate height, multiply jump speed by k and gravity scale by k*k.
For example, jump speed 6 -> 5.4 and gravity scale 2.2 -> 1.782 take approximately 11% longer.
Collision, jump release and terminal fall speed can affect the actual trajectory.


CHAPTER 2 DOUBLE JUMP
Shared Inspector asset: Assets/_Project/Settings/Chapter2PlayerSettings.asset > Jump abilities > Allow Double Jump.
RunnerPlayer.prefab and FirebaseRemoteConfigSettings reference this same asset; future Chapter 2 scene instances inherit it.
The initial toggle is ON, preserving the existing RunnerPlayer setup.
Add ch2_allow_double_jump in Firebase Console as BOOLEAN, default true. false disables the extra mid-air jump.
Add this key individually to preserve current published tuning and parameter groups; do not upload an old full template.
Firebase overrides the local toggle on Android/iOS after fetch, when a new level instance starts.
Fetch In Editor OFF uses the local toggle in Unity; ON enables cloud testing.
Wall jumping is a separate existing ability. This double-jump toggle does not change Allow Wall Jump.
Existing installed apps need an updated build containing this Chapter 2 binding before they can read the new key.