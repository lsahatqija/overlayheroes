# Steam Cloud progression

The Windows build stores Adventure and Chaos checkpoints, the shared tarot collection, and the four equipped tarot slots in `progression.json` under Unity's `Application.persistentDataPath`. Use that file for manual backups and transfers while the game is closed.

In Steamworks, enable Steam Cloud for the app and set its per-user byte and file quotas. Under Steam Auto-Cloud, add this root path and publish the Steamworks configuration.

| Field | Value |
| --- | --- |
| Root | `WinAppDataLocalLow` |
| Subdirectory | `Blackout/HeroesOfArbarea` |
| Pattern | `progression.json` |
| OS | Windows |
| Recursive | Off |

The exact filename excludes temporary files used during atomic saves. Keep Dynamic Cloud Sync off for this setup and verify sync across normal game exits and launches. Steam Auto-Cloud uses the same local path for Steam users who share one Windows account.

On first access without a JSON file, the game imports existing Adventure, Chaos, and tarot progression from PlayerPrefs. The JSON file takes precedence on subsequent launches. The legacy values remain available for rollback. If migration fails, the game logs the failure and preserves the legacy data.

To verify the release setup, save progress on one device, exit the game, and wait for Steam to finish syncing. Launch on a second device with the same Steam account and check both campaign modes and the shared tarot collection. Repeat in the opposite direction. See the [Steam Cloud documentation](https://partner.steamgames.com/doc/features/cloud).
