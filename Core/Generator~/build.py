"""Rebuild offline with Unity 6000.7 or newer and cached references."""
from pathlib import Path
import argparse, hashlib, json, os, subprocess, tempfile

def compiler(editor):
    data = editor / 'Data'
    host = data / 'DotNetSdk/dotnet.exe'
    choices = list((data / 'DotNetSdk/sdk').glob('*/Roslyn/bincore/csc.dll'))
    if host.is_file() and choices:
        return host, max(choices, key=lambda p: tuple(int(x) for x in p.parents[2].name.split('-')[0].split('.')))
    raise FileNotFoundError('No supported Unity Roslyn compiler layout in ' + str(data))

def main():
    root = Path(__file__).resolve().parent
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--unity-editor', type=Path, default=Path(os.environ.get('UNITY', 'C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor')))
    parser.add_argument('--references', type=Path, default=Path(os.environ.get('NUGET', str(Path.home() / '.nuget/packages'))))
    parser.add_argument('--output', type=Path, default=root.parent / 'Runtime/Generator/RiseOnAnalyticsGenerator.dll')
    args = parser.parse_args()
    host, csc = compiler(args.unity_editor.resolve())
    refs = [args.references / p for p in [
        'netstandard.library/2.0.3/build/netstandard2.0/ref/netstandard.dll',
        'microsoft.codeanalysis.common/4.3.0/lib/netstandard2.0/Microsoft.CodeAnalysis.dll',
        'microsoft.codeanalysis.csharp/4.3.0/lib/netstandard2.0/Microsoft.CodeAnalysis.CSharp.dll',
        'system.collections.immutable/6.0.0/lib/netstandard2.0/System.Collections.Immutable.dll']]
    source = root / 'RiseOnAnalyticsGenerator.cs'
    inputs = [host, csc, source, *refs]
    for p in inputs:
        if not p.is_file():
            raise FileNotFoundError('Required offline compiler input is missing: ' + str(p))
    args.output = args.output.resolve()
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix='.build-', dir=root) as temp:
        env = os.environ.copy()
        env.update(DOTNET_GENERATE_ASPNET_CERTIFICATE='false', DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='false',
                   DOTNET_CLI_TELEMETRY_OPTOUT='1', DOTNET_NOLOGO='1', DOTNET_CLI_HOME=temp + '/home',
                   TEMP=temp, TMP=temp, NUGET_PACKAGES=temp + '/nuget', NUGET_HTTP_CACHE_PATH=temp + '/http',
                   NUGET_PLUGINS_CACHE_PATH=temp + '/plugins')
        command = [str(host), str(csc), '-nologo', '-nostdlib', '-noconfig', '-target:library',
                   '-optimize+', '-deterministic', '-langversion:9', '-out:' + str(args.output),
                   *['-reference:' + str(p.resolve()) for p in refs], str(source)]
        result = subprocess.run(command, env=env, capture_output=True, timeout=90,
                                creationflags=subprocess.CREATE_NO_WINDOW if os.name == 'nt' else 0)
        if result.returncode:
            print((result.stdout + result.stderr).decode('utf-8', errors='replace'))
            return result.returncode
    digest = lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
    print(json.dumps(dict(ok=True, command=command, inputs={str(p): digest(p) for p in inputs},
                          output=str(args.output), sha256=digest(args.output), offline=True, isolatedCachesRemoved=True)))
    return 0

if __name__ == '__main__':
    raise SystemExit(main())
