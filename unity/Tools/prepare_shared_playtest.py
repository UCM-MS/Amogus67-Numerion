"""Prepare an isolated PC test profile for the real shared-room SDK; never launches or publishes anything."""
from pathlib import Path
import argparse
import json
import re
from urllib.parse import urlsplit
import uuid

ROOT = Path(__file__).resolve().parents[1]


def prepare(origin, timeout, accessory=0):
    origin = origin.rstrip('/')
    parsed = urlsplit(origin)
    if (parsed.username or parsed.password or parsed.query or parsed.fragment or parsed.path
            or parsed.scheme not in ('http', 'https') or not parsed.hostname
            or (parsed.scheme == 'http' and parsed.hostname not in ('127.0.0.1', 'localhost', '::1'))):
        raise ValueError('Use a bare HTTPS origin or a loopback development server, without credentials or query parameters.')
    if accessory not in range(8):
        raise ValueError('The isolated fixture accessory must be0..7.')
    purchases = []
    if accessory >= 4:
        catalog = (ROOT/'Assets/Lumen/Core/WardrobeCatalog.cs').read_text(encoding='utf-8')
        item = re.search(r'new WardrobeItem\("([^"]+)",[^\n]*,\s*'+str(accessory)+r',\s*\d+\)', catalog)
        if not item:
            raise ValueError('Fixture accessory is not registered in the actual catalog.')
        purchases.append('wardrobe.v1:'+item.group(1))
    version = re.search(r'(?m)^\s*bundleVersion:\s*(\S+)', (ROOT/'ProjectSettings/ProjectSettings.asset').read_text()).group(1)
    run_id = uuid.uuid4().hex[:12]
    run = (ROOT/'Artifacts'/('crossplay-'+version)/run_id).resolve()
    run.relative_to((ROOT/'Artifacts').resolve())
    profile = run/'profiles'/run_id
    profile.mkdir(parents=True, exist_ok=False)
    save = {
        'HasCreatedProfile': True, 'FrameLimit': 30, 'TextureSize': 2048,
        'Profile': {'SchemaVersion': 2, 'DisplayName': 'Numerion PC QA', 'Grade': 7, 'AgeBand': 1,
                    'Appearance': {'SkinTone': 0, 'OutfitColor': 0, 'HairStyle': 0, 'Accessory': accessory},
                    'Progress': {'XP': 0, 'Coins': 0, 'Mastery': []}},
        'Companions': {'Owned': [{'SpeciesId': 'zlomko', 'Nickname': 'Zlomko', 'XP': 0, 'Bond': 0, 'Gear': 0}],
                       'EquippedId': 'zlomko', 'StarterClaimed': True},
        'BattleParty': ['zlomko'], 'Tutorial': {'Active': False, 'Complete': True}, 'Collected': [], 'Purchases': purchases,
        'Options': {'MasterVolume': 0, 'MusicVolume': 0, 'EffectsVolume': 0, 'AmbienceVolume': 0,
                    'MouseSensitivity': 1, 'FieldOfView': 62, 'InterfaceScale': 1, 'PetHelp': True, 'ShowNames': True}
    }
    (profile/'lumen-native-v1.json').write_text(json.dumps(save, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    evidence = run/'native-evidence.json'
    launch = {'version': version, 'runId': run_id, 'fixtureAccessory': accessory, 'executable': str(ROOT/'Builds/Windows/LumenAcademy.exe'),
              'output': str(evidence), 'log': str(run/'native.log'),
              'arguments': ['-batchmode', '-nographics', '-lumen-online-smoke', 'host',
                            '-lumen-profile-directory', str(run), '-lumen-profile-suffix', run_id,
                            '-lumen-online-origin', origin, '-lumen-online-smoke-output', str(evidence),
                            '-lumen-online-smoke-timeout', str(timeout), '-lumen-online-smoke-quit', '-logFile', str(run/'native.log')],
              'scope': 'Isolated real PC SDK host. Join its six-character room code from the Web player, move at least0.75m, challenge it and finish a mathematical battle. Native evidence does not prove PC rendered graphics.'}
    (run/'launch.json').write_text(json.dumps(launch, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    print(json.dumps(launch, ensure_ascii=False))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--origin', default='http://127.0.0.1:4174')
    parser.add_argument('--timeout', type=int, default=900, choices=range(30, 1801), metavar='30..1800')
    parser.add_argument('--accessory',type=int,choices=range(8),default=0,help='Pre-owned cosmetic for the isolated QA fixture only; never grants an item to a normal profile.')
    arguments = parser.parse_args()
    prepare(arguments.origin, arguments.timeout, arguments.accessory)
