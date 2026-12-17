# Security policy

Navpaky sees every keystroke, so security reports are taken seriously.

## Supported versions

Only the latest stable release gets security fixes. Pre-releases (`-rc.N`, `-beta.N`) are not
supported.

## Reporting a vulnerability

Use GitHub's private vulnerability reporting: open the **Security** tab of this repository and
choose **Report a vulnerability**. Do not open a public issue or pull request for a vulnerability.

Please include:

- the Navpaky version and how it was installed (GitHub installer, portable copy or Store);
- what you did, what happened and what you expected;
- the impact as you understand it;
- steps or a small proof of concept that reproduces it.

Send no real typed text, passwords, window titles or screenshots with personal data. Use invented
words and examples only; see [docs/privacy.md](docs/privacy.md) for what Navpaky itself handles.

## What happens next

Navpaky is maintained by one person, so replies and fixes are best effort and carry no fixed
deadline. The report is acknowledged, assessed, and fixed in a new release when it is confirmed.
Please keep the details private until that release is out; the fix is then disclosed together with
credit to the reporter, unless you prefer to stay anonymous.

## Scope

Areas where a report is most useful:

- the keyboard hook and injected input (what is captured, what is typed back);
- the update signature check and the release signing described in
  [docs/release.md](docs/release.md);
- the installer and the setup wizard, including elevation;
- the data files Navpaky keeps (settings, word lists, statistics, logs).
