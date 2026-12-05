# Basic axe enemies

Open `Assets/Tapasya/Scenes/EnemyArena.unity` and press Play. The arena contains the existing combat player, camera, mobile HUD and three enemies on a clear raised floor. The original playground is preserved. Enemy visuals, avatar, axe, locomotion controller and attack clip are reused from the configured player.

`Assets/Tapasya/Prefabs/AxeEnemy.prefab` is reusable. Assign **EnemyAI → Target** to the scene player; if omitted it resolves the player once at spawn. No input components or player combat controller are installed on enemies. Health and damage reception use the existing CombatHealth and EnemyDamageReceiver.

Enemies use shared red variants of the player's body, arms and legs materials in `Assets/Tapasya/Materials`. They preserve the source textures and URP shader; no texture copies or per-instance runtime materials are needed. Edit the variants' Base Color to retune the appearance.

Inspector tuning:

- Detection/lose range: distance thresholds with hysteresis.
- Move/turn speed, attack range/half angle: direct CharacterController steering and attack reach/facing.
- Attack: existing CombatMove animation reference. Its unblockable flag is respected. Player move assets are not modified.
- Damage/cooldown/hit timing: enemy-specific damage, recovery seconds and normalized animation progress for the single strike. Default timing matches the first axe clip's hit start.
- Hit/parry recovery: seconds of attack interruption.
- Near/far update: staggered decision intervals. Movement and active animation timing remain smooth per frame. No per-frame player searches, attack overlap queries, NavMesh agents, rigidbodies or new animation assets.

States: Idle → Chase → Attack → Recover. Damage/parry enters Hit; health depletion enters Dead and disables movement, AI and animation. Attacks go through ShastraCombatController.ReceiveDamage, preserving dodge invulnerability, directional block and parry. An attack commits its facing at startup and can miss if the player moves out of reach. Only the assigned player is targeted; enemies do not damage one another.

Limitations: movement is direct steering for open arenas, without obstacle navigation. Hit reaction reuses a brief defensive axe pose; death uses a static fallen pose. No respawn/pooling is implemented. The existing player WeaponHitbox still uses its original overlap sampling.

Manual setup is unnecessary for the generated arena. For another scene, place AxeEnemy instances on walkable ground and assign the player reference. The prefab's existing CharacterController supplies gravity and collision. Use **Tools → Tapasya → Create Enemy Test Arena** to recreate the arena if its scene asset is removed; the menu opens an existing arena without overwriting it.

For a destructive runtime smoke check, enter Play mode and choose **Tools → Tapasya → Validate Enemy AI in Play Mode**. It checks attack damage, single damage delivery, interruption, parry and death; restart Play mode afterward to restore the arena.

**Tools → Tapasya → Run Enemy AI Smoke Check** enters Play mode automatically and also checks directional block mitigation and dodge invulnerability. These checks passed in the connected Unity Editor. Dodge testing supplies the existing combat controller's invulnerable clip progress directly; manual testing remains useful for control feel and visual timing on a mobile device.
