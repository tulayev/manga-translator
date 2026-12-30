# Git and Documentation Rules

- Keep commits focused when working on a feature.
- Start every commit message with one of these types: `type: message`.
  - `feat`: new behaviour
  - `fix`: a bug fix
  - `refactor`: a code change that keeps behaviour the same
  - `chore`: everything else, such as documentation, setup, dependencies and tests on their own
- Do not commit generated binaries, model weights or local upload directories unless explicitly intended.
- Add a suitable .gitignore.
- Document large local dependencies and model installation.
- README should explain how to reproduce the project locally from a clean machine.
- Record known limitations honestly.
