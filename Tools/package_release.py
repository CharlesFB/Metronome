#!/usr/bin/env python3
"""After PackageVerification.ExportLegacy, create same-source UPM and legacy archives.
Usage: python3 Tools/package_release.py [raw Unity export, default /tmp/FB.Metronome-0.1.0.unitypackage]
"""
from pathlib import Path
import io
import json
import sys
import tarfile
import uuid

project = Path(__file__).resolve().parents[1]
package = project / 'Packages/com.fb.metronome'
version = json.loads((package / 'package.json').read_text())['version']
dist = project / 'Dist'
dist.mkdir(exist_ok=True)
with tarfile.open(dist / f'com.fb.metronome-{version}.tgz', 'w:gz') as archive:
    archive.add(package, arcname='package')
raw = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(f'/tmp/FB.Metronome-{version}.unitypackage')
with tarfile.open(raw) as original, tarfile.open(dist / f'FB.Metronome-{version}.unitypackage', 'w:gz') as archive:
    excluded = set()
    for member in original.getmembers():
        if member.name.endswith('/pathname') and '/Tests' in original.extractfile(member).read().decode():
            excluded.add(member.name.lstrip('./').split('/')[0])
    for member in original.getmembers():
        if member.name.lstrip('./').split('/')[0] in excluded:
            continue
        data = original.extractfile(member).read() if member.isfile() else None
        if member.name.endswith('/pathname'):
            data = data.replace(b'Packages/com.fb.metronome/', b'Assets/FB.Metronome/')
            member.size = len(data)
        archive.addfile(member, io.BytesIO(data) if data is not None else None)

    def add_asset(path, destination, replacement=None):
        meta = Path(str(path) + '.meta')
        meta_text = meta.read_text() if meta.exists() else 'fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + '\n'
        guid = meta_text.split('guid: ')[1].splitlines()[0]
        for name, data in [('asset', replacement if replacement is not None else path.read_bytes()),
                           ('asset.meta', meta_text.encode()), ('pathname', destination.encode())]:
            member = tarfile.TarInfo(guid + '/' + name)
            member.size = len(data)
            archive.addfile(member, io.BytesIO(data))

    for folder, destination in [('Samples~/MinimalRhythm', 'Samples/MinimalRhythm'), ('Documentation~', 'Documentation')]:
        for path in (package / folder).rglob('*'):
            if path.is_file() and not path.name.endswith('.meta'):
                add_asset(path, 'Assets/FB.Metronome/' + destination + '/' + str(path.relative_to(package / folder)))
    for name in ['LICENSE.md', 'Third Party Notices.md', 'CHANGELOG.md', 'README.md']:
        replacement = None
        if name == 'README.md':
            replacement = ('# FB Metronome (unitypackage)\n\nOpen Samples/MinimalRhythm/MinimalRhythm.unity and press Play.\n'
                           'See Documentation/QuickStart.md for APIs and timeline editing.\n'
                           'Do not install this alongside the UPM version: GUIDs and assembly names are shared.\n'
                           'Tests are supplied in the UPM source distribution.\n').encode()
        add_asset(package / name, 'Assets/FB.Metronome/' + name, replacement)
print('Created UPM tgz and unitypackage in', dist)
