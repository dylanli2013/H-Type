# H-Type

Open this project in Unity 6.3 LTS (6000.3.10f1). Choose **Tools → H-Type → Open Game Scene**, then press **Play** in Unity. Use a portrait Game view for the phone layout.

Choose **Fingerspelling** to tap letters in order or type A–Z on an Editor keyboard. The first matching letter locks the closest eligible ship until you complete its word. Choose **Vocabulary Practice** to tap a full word. Clear ships before they cross the defense line.

## Build for Android

1. In Unity Hub, make sure Unity 6000.3.10f1 has **Android Build Support**, **Android SDK & NDK Tools**, and **OpenJDK**. Unity's Android external tools preferences should point to these modules.
2. Open **File → Build Profiles**, select **Android**, and switch platforms if needed. The build scene list starts with **ASL Space Defense**. The original SampleScene is available in the project.
3. Select **Build** for a local APK, or **Build And Run** with a connected Android phone. For a release, configure your own Android package identifier and signing credentials in Player Settings.

## Edit and extend

- **Assets/H-Type/Data/Vocabulary.asset** contains the alphabet and three vocabulary tiers. Entries have optional sprite and video reference fields. The Learn screen currently shows the written entries.
- **Assets/H-Type/Data/Difficulty.asset** controls descent speed, spawn pacing and capacity. A Normal run starts at 0.6 units per second across a 12-unit approach, with a four-second spawn interval and three active ships.
- **Assets/H-Type/Prefabs/Enemy Ship.prefab** holds the ship, word label and target brackets.
- **Assets/H-Type/Runtime/ISignInputProvider.cs** is the recognition boundary. Assign a component implementing the interface to the scene controller's **Sign Input Provider** field. Publish letters or complete words on Unity's main thread according to the selected practice mode. Turn off **Show Mock Input** to reclaim that space when using a replacement provider.
- **Window → General → Test Runner** runs the Edit Mode logic tests and Play Mode scene tests in **Assets/H-Type/Tests**.

Normal builds use the project's existing URP, uGUI, TextMeshPro, and Input System. Music and effects are synthesized locally. Settings and the shared high score are saved on the device.
