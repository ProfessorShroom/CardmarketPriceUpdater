import re
import sys

CSPROJ = "src/Avalonia/PlutoPrice-Updater.App.csproj"
REPO = "https://github.com/ProfessorShroom/PlutoPriceUpdater"

# Full releases go in update.xml, which every copy reads. Betas go in update-beta.xml, which only betas read.
# A beta's links name its tag, because releases/latest never points at a prerelease.
RELEASE_FILE = "update.xml"
BETA_FILE = "update-beta.xml"

BETA_TEMPLATE = """<?xml version="1.0" encoding="UTF-8"?>
<item>
    <version>0.0.0.0b0</version>
    <url></url>
    <portableUrl></portableUrl>
    <changelog>""" + REPO + """/blob/main/CHANGELOG-BETA.md</changelog>
    <mandatory>false</mandatory>
</item>
"""


def download_base(version, beta):
    if beta is None:
        return REPO + "/releases/latest/download/"
    return f"{REPO}/releases/download/v{version}/"


MAC_FILES = {"macArm64Url": "PlutoPriceUpdater-macOS-arm64.zip", "macX64Url": "PlutoPriceUpdater-macOS-x64.zip"}


def set_element(xml, name, value, after):
    if value is None:
        return re.sub(rf"\s*<{name}>[^<]*</{name}>", "", xml)
    if f"<{name}>" in xml:
        return re.sub(rf"<{name}>[^<]*</{name}>", f"<{name}>{value}</{name}>", xml)
    return re.sub(rf"(\s*)(<{after}>[^<]*</{after}>)", rf"\1\2\1<{name}>{value}</{name}>", xml, count=1)


def set_urls(xml, base, mac):
    installer = base + "PlutoPriceUpdater-Setup.exe"
    portable = base + "PlutoPriceUpdater.exe"
    xml = re.sub(r"<url>[^<]*</url>", f"<url>{installer}</url>", xml)
    xml = set_element(xml, "portableUrl", portable, "url")
    previous = "portableUrl"
    for name, file in MAC_FILES.items():
        xml = set_element(xml, name, base + file if mac else None, previous)
        previous = name
    return xml


def parse(version):
    """'5.2.0.0b3' -> ((5, 2, 0, 0), 3); '5.2.0.0' -> ((5, 2, 0, 0), None)."""
    match = re.fullmatch(r"(\d+\.\d+\.\d+\.\d+)(?:b(\d+))?", version)
    if not match:
        return None
    numbers = tuple(int(part) for part in match[1].split("."))
    return numbers, int(match[2]) if match[2] else None


def rank(parsed):
    # A full release is newer than any beta of the same version.
    numbers, beta = parsed
    return numbers, float("inf") if beta is None else beta


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    mac = "--mac" in sys.argv[1:]
    version = args[0].removeprefix("v")
    parsed = parse(version)
    if not parsed:
        sys.exit(f"'{version}' isn't a release or beta version")
    numbers, beta = parsed
    path = RELEASE_FILE if beta is None else BETA_FILE

    try:
        with open(path, encoding="utf-8", newline="") as file:
            xml = file.read()
    except FileNotFoundError:
        if beta is None:
            sys.exit(f"{path} is missing")
        xml = BETA_TEMPLATE
    current = re.search(r"<version>([^<]*)</version>", xml)
    current_parsed = parse(current[1]) if current else None
    if not current_parsed:
        sys.exit(f"{path} doesn't have a version")
    if rank(parsed) <= rank(current_parsed):
        print(f"{path} is already at {current[1]}, leaving it alone")
        return

    with open(CSPROJ, encoding="utf-8-sig") as file:
        csproj = file.read()
    assembly = re.search(r"<AssemblyVersion>([^<]*)</AssemblyVersion>", csproj)
    informational = re.search(r"<InformationalVersion>([^<]*)</InformationalVersion>", csproj)
    built = informational[1] if informational else assembly[1] if assembly else None
    if not assembly or parse(assembly[1]) != (numbers, None) or built != version:
        sys.exit(f"The app was built as {built or 'unknown'} but the tag is {version}, not updating {path}")

    with open(path, "w", encoding="utf-8", newline="") as file:
        file.write(set_urls(xml.replace(current[0], f"<version>{version}</version>"), download_base(version, beta), mac))
    print(f"{path} set to {version}")


if __name__ == "__main__":
    main()
