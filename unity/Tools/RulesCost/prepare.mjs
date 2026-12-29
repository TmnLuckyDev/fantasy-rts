import { mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';

const source = new URL('../../Assets/AshAndIron/Simulation/', import.meta.url);
const output = new URL('obj/sources/', import.meta.url);
const profile = process.argv[2] === 'profile';
mkdirSync(output, { recursive: true });

const probes = {
    FirstMatchSimulation: {
        Walk: 'Path', WillWalk: 'Path', TeamSees: 'Sight',
        AutoTarget: 'Targets', AdvanceTarget: 'Targets', RaidTarget: 'Targets',
        PickAcquire: 'Targets', DefenseShot: 'Targets', AttackTarget: 'Targets',
        Find: 'Targets', ThinkComputer: 'Computer',
    },
    FirstMatchTerrain: {
        RecomputeFog: 'Sight', Distance: 'Path', WorkerDistance: 'Path',
        NextStep: 'Path', ShipDistance: 'Path', ShipStep: 'Path',
    },
    FirstMatchWalls: { BeginRouting: 'Path', View: 'Path' },
    FirstMatchCommands: { 'Apply(?=\\(MatchState s, MatchCommand c, out)': 'Commands' },
};

for (const file of readdirSync(source).filter(name => name.endsWith('.cs'))) {
    let code = readFileSync(new URL(file, source), 'utf8');
    for (const [method, part] of Object.entries(profile ? probes[file.slice(0, -3)] ?? {} : {})) {
        const declaration = new RegExp(
            '^(        (?:public |internal |private )?(?:static )?\\w+ ' + method +
            '\\([^\\r\\n]*?\\))[ \\t]*(=>[^;]+;|\\r?\\n[ \\t]*\\{|\\{)', 'm');
        const match = code.match(declaration);
        if (!match) throw new Error('Missing probe: ' + file + '.' + method);
        const scope = 'using var measured = Meter.Enter(Part.' + part + ');';
        const body = match[2].startsWith('=>')
            ? '\n        { ' + scope + ' return ' + match[2].slice(2).trim() + ' }'
            : match[2] + ' ' + scope;
        code = code.replace(declaration, () => match[1] + body);
    }
    writeFileSync(new URL(file, output), code);
}

const bot = new URL('../../Assets/AshAndIron/Editor/FirstMatchEasyBot.cs', import.meta.url);
const code = readFileSync(bot, 'utf8');
if (!code.includes('    sealed class Bot')) throw new Error('Missing scripted player');
writeFileSync(new URL('FirstMatchEasyBot.cs', output), code.replace('    sealed class Bot', '    public sealed class Bot'));
