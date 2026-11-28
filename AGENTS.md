# Unity authoring preferences

- Keep UI and editable gameplay objects as serialized GameObjects/components in scenes or prefabs, visible in the Hierarchy and Inspector in Edit Mode.
- Runtime code should use those authored references for input, state, counters and animation. Do not create essential UI only when Play starts.
- Expose editable settings with serialized fields. Author UI geometry with RectTransforms, native layout components and serialized anchors so user edits survive Play Mode.
- Preserve the user's current source, scene, prefab and asset changes. Preserve Unity .meta GUIDs when moving assets.
- For the chapter map, completed levels can be selected and replayed. Future levels unlock in order. Replaying must preserve progression and earned rewards.
- Do not add the helper sentence "Chọn màn đã qua để chơi lại" beneath the replay button. Its label already communicates the action.
