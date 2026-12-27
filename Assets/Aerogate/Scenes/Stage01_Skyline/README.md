# Stage01 Skyline

Open Assets/Aerogate/Scenes/Stage01_Skyline/Stage01_Skyline.unity, press Play, and select Fly Skyline in the Aerogate menu. The player drone starts above the blue launch roof. Enter the space above the amber arrival roof to finish.

- W/A/S/D or arrow keys move the drone. Q/E turn it.
- Space climbs and Left Ctrl descends.
- A building collision opens the original crash panel. Select Retry or press R to respawn and fly again. Main Menu on the crash and finish panels returns to the Skyline start screen.
- Escape opens the original pause panel during flight.

Move a building by selecting its named lot parent. Each city and skyline lot has a fitted box collider, and its child stays linked to the imported prefab. Adjust the lot collider if you change its child geometry. The launch and arrival buildings are under 02_City_Blocks/Terminal_Buildings. The decks have safe-pad colliders, and the finish trigger is a separate object.

The empty transforms under 05_Integration_References are the route anchors. Main_Route begins at 01_Start_DroneSpawn and ends at 06_Finish. The main and alternate route markers follow their numbered order. Navigation validation checks a 3 m radius around ordinary obstacles and the drone's turning envelope above the two terminal roofs.

The player, safe decks, finish trigger, and reused Canvas and EventSystem are grouped under 06_Flight_Setup. Skyline uses the original start, pause, crash, and finish panels. The course has zero rings, and its Retry button restarts flight directly.

The Aerogate > Skyline menu offers source inspection, stage generation, and validation. Generate Stage01 rebuilds the scene from Assets/Aerogate/Editor/Stage01SkylineBuilder.cs and replaces manual scene edits. Validate Open Stage01 checks the current scene after moves. Stage-specific materials in this folder use the imported pack's textures with URP Lit.

