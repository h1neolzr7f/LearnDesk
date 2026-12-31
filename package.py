"""Build the per-user Windows Installer package with CPython 3.11 (x64)."""

from pathlib import Path
import os
import msilib as m
from msilib import schema, sequence

os.chdir(Path(__file__).resolve().parent)


def rows(table, *items):
    m.add_data(db, table, list(items))


name = "LearnDesk-1.6.0-x64.msi"
db = m.init_database(
    name,
    schema,
    "LearnDesk",
    "{F8DA3B48-04B1-4A7F-95E7-66FCC62A30A9}",
    "1.6.0",
    "LearnDesk",
)
summary = db.GetSummaryInformation(20)
summary.SetProperty(m.PID_WORDCOUNT, 10)
summary.SetProperty(m.PID_PAGECOUNT, 500)
summary.SetProperty(m.PID_TEMPLATE, "x64;1033")
summary.Persist()
rows(
    "Property",
    ("UpgradeCode", "{4DE2BBA5-DED6-430A-A2C1-56E7340F65C2}"),
    ("DefaultUIFont", "Normal"),
    ("ARPNOMODIFY", "1"),
    ("ARPNOREPAIR", "1"),
    ("ARPPRODUCTICON", "Product.ico"),
    ("INSTALLLEVEL", "1"),
)
rows("Property", ("SecureCustomProperties", "PREVIOUSPRODUCTS"))
rows(
    "Upgrade",
    (
        "{4DE2BBA5-DED6-430A-A2C1-56E7340F65C2}",
        "1.0.0",
        "1.6.0",
        None,
        256,
        None,
        "PREVIOUSPRODUCTS",
    ),
)
rows("Icon", ("Product.ico", m.Binary("app.ico")))
rows(
    "TextStyle",
    ("Normal", "Segoe UI", 10, 0, None),
    ("Head", "Segoe UI", 16, 0x604520, 1),
)
rows(
    "Directory",
    ("TARGETDIR", None, "SourceDir"),
    ("LocalAppDataFolder", "TARGETDIR", "."),
    ("APPDIR", "LocalAppDataFolder", "LRNDESK|LearnDesk"),
    ("ProgramMenuFolder", "TARGETDIR", "."),
)
rows("Feature", ("Desktop", None, "LearnDesk", None, 1, 1, "APPDIR", 0))
rows(
    "Component",
    (
        "Core",
        "{BBDA2345-50A5-47FC-98B3-793A32562D1B}",
        "APPDIR",
        260,
        None,
        "IsInstalled",
    ),
)
rows("FeatureComponents", ("Desktop", "Core"))
rows(
    "Registry",
    ("IsInstalled", 1, r"Software\LearnDesk", "InstalledVersion", "1.6.0", "Core"),
)
rows(
    "Shortcut",
    (
        "Menu",
        "ProgramMenuFolder",
        "LRNDESK|LearnDesk",
        "Core",
        "[#DeskApp]",
        None,
        "LearnDesk",
        None,
        None,
        None,
        1,
        "APPDIR",
    ),
)
rows("RemoveFile", ("RemoveEmptyFolder", "Core", None, "APPDIR", 2))
cab = m.CAB("AppFiles")
idx, fid = cab.append(str(Path("LearnDesk.exe").resolve()), "LearnDesk.exe", "DeskApp")
rows(
    "File",
    (
        fid,
        "Core",
        "LRNDESK.EXE|LearnDesk.exe",
        Path("LearnDesk.exe").stat().st_size,
        "1.6.0.0",
        None,
        512,
        idx,
    ),
)
cab.commit(db)
for t in ["AdminExecuteSequence", "InstallExecuteSequence", "AdvtExecuteSequence"]:
    rows(t, *getattr(sequence, t))
rows("AdminUISequence", *[r for r in sequence.AdminUISequence if r[2] > 0])
rows(
    "InstallUISequence",
    *[r for r in sequence.InstallUISequence if r[2] > 0],
    ("Intro", "NOT Installed", 1230),
    ("Remove", "Installed", 1240),
    ("Finish", None, -1),
    ("Fatal", None, -3),
)


def dlg(k, title, description, btn, remove=False):
    intro = k in ("Intro", "Remove")
    d = m.Dialog(
        db,
        k,
        50,
        50,
        332,
        159,
        3,
        "LearnDesk   /   Windows x64",
        "Do",
        "Do",
        "Cancel" if intro else "Do",
    )
    d.text("Title", 18, 16, 298, 27, 3, "{\\Head}" + title)
    d.text("Description", 18, 55, 292, 58, 3, description)
    b = d.pushbutton("Do", 219, 122, 91, 23, 3, btn, "Cancel" if intro else "Do")
    if remove:
        b.event("[REMOVE]", "ALL", "1", 1)
    b.event("EndDialog", "Return", "1", 2)
    if intro:
        d.pushbutton("Cancel", 127, 122, 81, 23, 3, "Cancel", "Do").event(
            "EndDialog", "Exit"
        )


dlg(
    "Intro",
    "Install LearnDesk",
    "Add LearnDesk to the Start menu for your Windows account. The app includes Chinese lessons and can connect to your own AI provider. Requires .NET Framework 4.8.",
    "Install",
)
dlg(
    "Remove",
    "Remove LearnDesk?",
    "Close LearnDesk first. Uninstall removes the application and shortcut. Local learning data will be kept in your Windows user account.",
    "Uninstall",
    True,
)
dlg(
    "Finish",
    "Setup complete",
    "Use the Start menu to open LearnDesk after installation.",
    "Close",
)
dlg(
    "Fatal",
    "Setup could not finish",
    "Please close the application, check your permissions, and try again.",
    "Close",
)
db.Commit()
del db
print(name, Path(name).stat().st_size)
