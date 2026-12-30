# Constitution

These principles outrank feature specs and plans. A spec that conflicts with one must change, or the principle must be amended first through a decision record approved by the project owner.

1. **Local and free by default.** The default setup needs no paid API, cloud service or GPU. Uploaded images and their text never leave the machine. Network access is needed only to install software and download models.
2. **The source is never altered.** Uploaded originals are read-only. Every result is a new file at the original pixel dimensions.
3. **Only the text changes.** Pixels outside the text being replaced and the area where its translation is drawn stay identical.
4. **Safe over aggressive.** When the system is unsure, it leaves the artwork alone and flags the block for the user.
5. **Nothing fails silently.** Text is never truncated without a visible warning. Low confidence, failed blocks and failed pages are shown to the user, with enough detail stored to diagnose them.
6. **The user has the last word.** Every translation can be edited and rendered again.
7. **Projects are private to their owner.** Ownership is enforced on the server for every project, page, block and image.
8. **Input is untrusted.** This covers uploaded files, archive entries, file names, OCR text and model output.
9. **Engines are replaceable.** Detection, OCR, translation, cleanup and rendering sit behind interfaces owned by the Application layer.
10. **The spec comes first.** Behaviour is specified before it is built and verified before it is called done.
11. **Simple before clever.** One codebase, one database, and two processes that share the same business logic. No speculative abstractions.
12. **Commercial use stays possible.** Models and libraries used by default must allow it.
