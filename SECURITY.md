# Security policy

This policy covers the ARK SplitScreen Enhanced installer and native core. For version 0.2.1, the target is Windows x64 with the Steam `preaquatica` 358.26 build of ARK: Survival Evolved in local single-player mode.

## Report a security problem privately

1. Open **Security → Advisories → Report a vulnerability** on the project repository if the button is available. See [GitHub's private reporting guide](https://docs.github.com/en/code-security/security-advisories/guidance-on-reporting-and-writing-information-about-vulnerabilities/privately-reporting-a-security-vulnerability).
2. If private reporting is unavailable, open an issue asking only for a private contact channel. Keep details out of the public issue and wait for a maintainer to provide that channel.
3. In the private report, give the version or commit, operating system, affected component, expected behaviour and potential impact. Include minimal, safe reproduction steps using disposable files when possible.

Useful reports include unexpected writes outside the chosen game folder, accepting a package with a mismatched checksum, unsafe restoration of a backup, or exposure of private information. For a problem in a third-party component, also use that project's security reporting process.

Do not share account IDs, tokens, private keys, full logs, crash dumps, backup folders or copyrighted game files. Redact personal paths from screenshots.

## If you suspect a problem

- Stop the installation or close the game. Preserve the affected files and backups before trying a repair. Keep the installer version, source URL and SHA-256 digest for your report.
- If a package fails verification or Windows blocks it, leave protections enabled. Do not add antivirus exclusions or override compatibility checks.
- If progress appears to be missing, preserve the entire `ShooterGame\Saved` directory, including both players' profiles and transfer stores. Avoid creating a replacement survivor or restoring a single map in isolation.

## Download and runtime boundaries

Use the project's release page for published builds. A checksum helps detect changes to a file. It cannot establish the publisher's identity on its own. Treat workflow artifacts and binaries from pull requests as untrusted development builds.

The optional HSF profile uses third-party software with separate licenses. Use the documented upstream sources for those packages. Keep ARK in local single-player mode without BattlEye while these mods are installed. Never use them on protected servers.
