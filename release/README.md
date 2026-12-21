# Windows release review

The MaxPower Games publisher runs **Check-Release.ps1** against a locally staged, signed build. **criteria.json** pins this game's public key, executable and minimum gameplay checks. Update those checks before staging when the release scope changes.

From this repository with PowerShell 7.3 or newer, substitute the publisher's stage directory and the original player path.

```powershell
./release/Check-Release.ps1 -Stage 'D:\Staging\v3' -Player 'D:\Player\WizardChess.exe'
```

The first run blocks and creates **Feature.review.json** next to the assets. For Beast Bowl pass **-ExtraAsset** with the launcher ZIP that will accompany the game. For a deliberately limited build labeled playtest in its signed notes, pass **-Scope Playtest** throughout. That report covers startup and limitations only and makes no claim of feature completeness.

1. Test the exact player. Record the reviewer, set each passed check to the JSON boolean true and add concrete evidence. Document any known blocking issues in blockers. Set blockers to an empty array only after triage and resolution. Keep reviews outside Git and uploads.
2. Run again. A missing result, changed archive, changed player, changed policy or outstanding blocker stops the release. Preserve stale review files separately and repeat the review when necessary.
3. Show Max the scope, evidence, notes and approval ID. **Ready for approval** leaves the build local. Only after Max approves this specific result may the publisher use **-Publish -Approve <ID>**. Editing the review changes its ID.

The checker runs synchronously on the publisher PC. It reads the signed manifest and parts, reassembles a temporary ZIP and compares every entry with the reviewed player. Leave space for one compressed copy. The checklist records human judgments and test results. It cannot independently prove gameplay quality or authenticate the reviewer. The ID prevents accidental release of different bytes. GitHub permissions govern direct uploads outside the publisher.
