import { useEffect, useState, useRef } from 'react'
import { createRoot } from 'react-dom/client'
import { QueryClient, QueryClientProvider, hashKey } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { zodResolver } from '@hookform/resolvers/zod'
import {
  ChartNoAxesCombined,
  Users,
  SlidersHorizontal,
  History,
  LibraryBig,
  Gamepad2,
  Play,
  ChevronRight,
  ArrowRight,
  RotateCcw,
  Copy,
  Download,
  ShieldCheck,
} from 'lucide-react'
import { Button } from './components/ui/button'
import { Results } from './Results'
import {
  useLibrary,
  useCompare,
  useResult,
  useSavePreset,
  useGame,
  usePerform,
  PlanPolicy,
  PlanFormation,
  PlanPosting,
  PlanStance,
  ComparisonTrials,
  ComparisonWeeks,
  type Plan,
  type Comparison,
  type Library,
  type Action,
  type Option,
  type Version,
} from './api'
import './style.css'

const pages = ['Overview', 'Heroes', 'Tuning', 'Presets', 'History', 'Game']
const icons = [ChartNoAxesCombined, Users, SlidersHorizontal, LibraryBig, History, Gamepad2]
const descriptions = {
  Idle: 'Starting schedule at home.',
  Casual: 'Starting schedule. Attempt a trip every other Monday.',
  Adventurer: 'Starting schedule. Attempt a trip every Monday.',
  Optimizer: 'Six best posted jobs each morning, one specialty session and rest.',
  Academy: 'Three specialty sessions daily and rest at night. No paid work.',
  Custom: 'Choose daytime work, training, lineup and dispatch frequency.',
}
const qc = new QueryClient({ defaultOptions: { queries: { retry: 1, refetchOnWindowFocus: false } } })
const basePlan = (settings: Plan['settings']): Plan => ({
  settings,
  policy: 'Adventurer',
  posting: 'BrokenWall',
  formation: 'ProtectCasters',
  stance: 'Balanced',
  paid: true,
  ranger: false,
  frequency: 1,
  practices: 1,
})
const keys = ['a', 'b'] as const
type Side = (typeof keys)[number]
const error = (e: unknown) => (e instanceof Error ? e.message : 'Please check your inputs.')
const title = (s: string) => s.replace(/([a-z])([A-Z])/g, '$1 $2')
const schema = z.object({ name: z.string().regex(/^[a-zA-Z0-9][a-zA-Z0-9 _.-]{0,39}$/) })
function Save({ save }: { save: (name: string) => void }) {
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm({ resolver: zodResolver(schema) })
  return (
    <form className="flex flex-wrap gap-3 items-center" onSubmit={handleSubmit((v) => save(v.name))}>
      <input placeholder="Preset name" aria-label="Preset name" {...register('name')} />
      <Button>Save version</Button>
      {errors.name && <small>Start with a letter or number. Use up to 40 characters.</small>}
    </form>
  )
}
function Pick<T extends string | number>({
  label,
  value,
  list,
  onChange,
}: {
  label: string
  value: T
  list: T[]
  onChange: (v: T) => void
}) {
  return (
    <label>
      {label}
      <select value={value} onChange={(e) => onChange(list[e.target.selectedIndex])}>
        {list.map((x) => (
          <option key={x} value={x}>
            {typeof x === 'number' ? x.toLocaleString('en-US') : title(x)}
          </option>
        ))}
      </select>
    </label>
  )
}
function Strategy({ plan, change }: { plan: Plan; change: (p: Partial<Plan>) => void }) {
  const custom = plan.policy === 'Custom'
  return (
    <section className="pad">
      <h2>Management policy</h2>
      <div className="fields">
        <Pick
          label="Strategy"
          value={plan.policy}
          list={Object.values(PlanPolicy)}
          onChange={(policy) => change({ policy })}
        />
        {custom && (
          <>
            <Pick
              label="Dispatch every N weeks (0 off)"
              value={plan.frequency}
              list={[0, 1, 2, 4] as Plan['frequency'][]}
              onChange={(frequency) => change({ frequency })}
            />
            <Pick
              label="Morning work"
              value={plan.paid ? 'Best posted' : 'None'}
              list={['Best posted', 'None']}
              onChange={(v) =>
                change({ paid: v !== 'None', practices: Math.min(plan.practices, v === 'None' ? 3 : 2) })
              }
            />
            <Pick
              label="Daily specialty sessions"
              value={plan.practices}
              list={plan.paid ? [0, 1, 2] : [0, 1, 2, 3]}
              onChange={(practices) => change({ practices })}
            />
            <Pick
              label="Fourth party member"
              value={plan.ranger ? 'Ranger' : 'Wizard'}
              list={['Wizard', 'Ranger']}
              onChange={(v) => change({ ranger: v === 'Ranger' })}
            />
          </>
        )}
        {(custom ? plan.frequency > 0 : ['Casual', 'Adventurer'].includes(plan.policy)) && (
          <>
            <Pick
              label="Posting"
              value={plan.posting}
              list={Object.values(PlanPosting)}
              onChange={(posting) => change({ posting })}
            />
            <Pick
              label="Formation"
              value={plan.formation}
              list={Object.values(PlanFormation)}
              onChange={(formation) => change({ formation })}
            />
            <Pick
              label="Stance"
              value={plan.stance}
              list={Object.values(PlanStance)}
              onChange={(stance) => change({ stance })}
            />
          </>
        )}
      </div>
      <p>
        {descriptions[plan.policy]} Standard six, no hiring or purchases. Class priorities, last-standing
        retreat and first perk offered.
      </p>
    </section>
  )
}
function Summary({ plan }: { plan: Plan }) {
  const custom = plan.policy === 'Custom'
  const trips = custom ? plan.frequency > 0 : ['Adventurer', 'Casual'].includes(plan.policy)
  return (
    <p>
      <b>{plan.policy}</b> ·{' '}
      {custom
        ? (plan.paid ? 'Best paid work' : 'No work') +
          ' · ' +
          plan.practices +
          ' daily practices · ' +
          (trips
            ? 'Dispatch every ' + plan.frequency + ' week(s) with ' + (plan.ranger ? 'Ranger' : 'Wizard')
            : 'At home')
        : descriptions[plan.policy]}
      {trips && ' · ' + [plan.posting, plan.stance, plan.formation].map(title).join(' / ')}
    </p>
  )
}
function Settings({ options, a, b }: { options: Option[]; a: Plan['settings']; b: Plan['settings'] }) {
  const changed = options.filter((o) => a[o.key] !== b[o.key])
  return (
    <div className="changes">
      {changed.length ? (
        changed.map((o) => (
          <span key={o.key}>
            {o.label} &nbsp;{a[o.key]} → {b[o.key]}
          </span>
        ))
      ) : (
        <small>Identical balance settings</small>
      )}
    </div>
  )
}
function Game({ plan, seed, options }: { plan: Plan; seed: number; options: Option[] }) {
  const { data, refetch } = useGame()
  const mutation = usePerform()
  const [message, say] = useState('')
  if (!data) return <p>Reading local profiles…</p>
  const { campaign, defaults } = data
  const actions: Record<Action['action'], string> = {
    launch: 'Launch GuildWeek',
    trial: 'Play isolated trial',
    defaults: 'Apply to new campaigns',
    restore: 'Restore original defaults',
    migrate: 'Migrate existing campaign',
  }
  async function act(action: Action['action']) {
    const detail =
      action === 'migrate'
        ? 'Replace the campaign after saving a backup? Earned progress and opening funds stay unchanged. Stable cannot open tuned saves.'
        : action === 'restore'
          ? 'Restore prototype defaults for future games?'
          : action === 'defaults'
            ? 'Approve the selected settings for future games?'
            : action === 'trial'
              ? 'Start a separate campaign with the selected settings and seed?'
              : 'Open Latest with your normal campaigns?'
    if (!window.confirm(detail)) return
    try {
      const result = await mutation.mutateAsync({
        data: {
          settings: plan.settings,
          action,
          confirm: action === 'migrate' ? campaign!.digest : action,
          seed,
        },
      })
      say(result.message)
      await refetch()
    } catch (e) {
      say(error(e))
    }
  }
  const button = (k: Action['action'], disabled = false) => (
    <Button
      variant={k === 'trial' ? 'default' : 'outline'}
      disabled={disabled || mutation.isPending}
      onClick={() => act(k)}
    >
      {actions[k]}
    </Button>
  )
  return (
    <>
      {message && (
        <p role="status" className="notice">
          {message}
        </p>
      )}
      {data.warning && <p>{data.warning}</p>}
      <section className="pad">
        <h2>Windows player</h2>
        <p>
          Play the selected balance profile on seed {seed}. You manage the party yourself. Trial saves
          and display settings stay in a separate folder under Unity/Logs.
        </p>
        <div className="actions">
          {button('trial')}
          {button('launch')}
        </div>
      </section>
      <section className="pad">
        <h2>Future campaigns</h2>
        <p>Current defaults → selected settings</p>
        <Settings options={options} a={defaults} b={plan.settings} />
        <div className="actions">
          {button('defaults')}
          {button('restore')}
        </div>
      </section>
      <section className="pad">
        <h2>Existing campaign</h2>
        <p>
          {campaign
            ? 'Block ' +
              campaign.block +
              ' · ' +
              campaign.phase +
              ' · Saved settings → selected settings'
            : 'No readable primary campaign.'}
        </p>
        {campaign && <Settings options={options} a={campaign.settings} b={plan.settings} />}
        <p>
          Close the player with the party home first. Migration keeps opening cash and earned progress.
          Tuned saves need the new player. A backup is saved beside the original.
        </p>
        <div className="actions">
          {button('migrate', !campaign || !['Ready', 'Home'].includes(campaign.phase))}
          <Button variant="ghost" onClick={() => refetch()}>
            Refresh
          </Button>
        </div>
      </section>
    </>
  )
}

function Dashboard({ library, refresh }: { library: Library; refresh: () => void }) {
  const { options, presets, runs } = library
  const original = Object.fromEntries(options.map((o) => [o.key, o.value]))
  const [page, go] = useState(0),
    [side, choose] = useState<Side>('b')
  const [spec, edit] = useState<Comparison>(
    runs[0]?.spec ?? {
      a: { ...basePlan(original), policy: 'Casual' },
      b: basePlan(original),
      seed: 1,
      weeks: 12,
      trials: 100,
    },
  )
  const [id, select] = useState(runs[0]?.id ?? 0),
    [msg, say] = useState('')
  const compare = useCompare(),
    save = useSavePreset()
  const query = useResult(id, {
    query: { enabled: !!id, refetchInterval: (q) => (q.state.data?.state === 'running' ? 1200 : false) },
  })
  const data = query.data
  const plan = spec[side],
    other = side === 'a' ? 'b' : 'a'
  const update = (p: Partial<Comparison>) => edit({ ...spec, ...p })
  const change = (p: Partial<Plan>) => update({ [side]: { ...plan, ...p } })
  const busy = compare.isPending || runs.some((r) => r.state === 'running') || data?.state === 'running'
  const first = useRef(false)
  async function run() {
    try {
      const r = await compare.mutateAsync({ data: spec })
      select(r.id)
      go(0)
      refresh()
    } catch (e) {
      say(error(e))
      refresh()
    }
  }
  useEffect(() => {
    if (!runs.length && !first.current) {
      first.current = true
      void run()
    }
  }, [])
  useEffect(() => {
    if (data?.state && data.state !== 'running') refresh()
  }, [data?.state])
  useEffect(() => {
    if (msg) {
      const timer = setTimeout(() => say(''), 5000)
      return () => clearTimeout(timer)
    }
  }, [msg])
  async function store(name: string, p = plan) {
    try {
      const v = await save.mutateAsync({ data: { name, plan: p, schemaVersion: 1 } })
      refresh()
      say(v.name + ' · saved v' + v.version)
    } catch (e) {
      say(error(e))
    }
  }
  function load(v: Version, target: Side) {
    update({ [target]: v.plan })
    choose(target)
    go(2)
  }
  const valid =
    Number.isInteger(spec.seed) &&
    spec.seed >= 0 &&
    spec.seed <= 2e9 &&
    keys.every((k) =>
      options.every((o) => {
        const n = spec[k].settings[o.key]
        return Number.isInteger(n) && n >= o.min && n <= o.max
      }),
    )
  return (
    <div className="shell">
      <aside>
        <div className="brand">
          <svg width="37" height="42" viewBox="0 0 40 46" fill="none" aria-hidden="true">
            <path d="M20 2 37 8V24Q36 34 20 43Q4 34 3 24V8Z" stroke="#58e2bf" strokeWidth="2.5" />
            <path d="m10 15 10-5 10 5-10 5zM10 20l8 4v10l-8-7zM30 20l-8 4v10l8-7z" fill="#58e2bf" />
          </svg>
          <div>
            GUILD<span>Balance Lab</span>
          </div>
        </div>
        <div className="navlabel">Workspace</div>
        <nav>
          {pages.map((name, i) => {
            const Icon = icons[i]
            return (
              <button key={name} onClick={() => go(i)} className={page === i ? 'on' : ''}>
                <Icon size={18} />
                {name}
              </button>
            )
          })}
        </nav>
        <div className="bottom">
          <ShieldCheck size={18} /> Local simulation<small>Engine · {library.revision}</small>
        </div>
      </aside>
      <main>
        <header>
          <span>Adventurers’ Guild</span>
          <ChevronRight size={14} />
          <b>{pages[page]}</b>
          <span className="push online">Local</span>
          <Button size="sm" variant="outline" onClick={() => go(5)}>
            <Gamepad2 size={16} />
            Play game
          </Button>
        </header>
        <article>
          <div className="heading">
            <div>
              <div className="eyebrow">
                Balance Lab &nbsp; / &nbsp;{' '}
                {['Analysis', 'Development', 'Configuration', 'Library', 'Archive', 'Player'][page]}
              </div>
              <h1>
                {
                  [
                    'Strategy comparison',
                    'Hero development',
                    'Balance settings',
                    'Named presets',
                    'Run history',
                    'Play & campaigns',
                  ][page]
                }
              </h1>
            </div>
            {page < 3 && (
              <Button onClick={() => void run()} disabled={!valid || busy}>
                <Play size={15} fill="currentColor" />
                {busy ? 'Simulating…' : 'Run comparison'}
              </Button>
            )}
          </div>
          {msg && (
            <div className="notice" role="status">
              {msg}
            </div>
          )}
          {!valid && (
            <p className="notice">Check the seed and tuning ranges before running or applying.</p>
          )}
          {page === 0 && (
            <section className="setup">
              {keys.map((k) => (
                <div className={'choice ' + k} key={k}>
                  <Pick
                    label={k === 'a' ? 'A  /  Reference' : 'B  /  Challenger'}
                    value={spec[k].policy}
                    list={Object.values(PlanPolicy)}
                    onChange={(policy) => update({ [k]: { ...spec[k], policy } })}
                  />
                  <button
                    aria-label={'Tune ' + k.toUpperCase()}
                    onClick={() => {
                      choose(k)
                      go(2)
                    }}
                  >
                    <SlidersHorizontal size={16} />
                  </button>
                </div>
              ))}
              <Pick
                label="Weeks"
                list={Object.values(ComparisonWeeks)}
                value={spec.weeks}
                onChange={(weeks) => update({ weeks })}
              />
              <Pick
                label="Trials per side"
                list={Object.values(ComparisonTrials)}
                value={spec.trials}
                onChange={(trials) => update({ trials })}
              />
              <label>
                First seed
                <input
                  type="number"
                  min="0"
                  max="2000000000"
                  value={Number.isNaN(spec.seed) ? '' : spec.seed}
                  onChange={(e) => update({ seed: e.target.valueAsNumber })}
                />
              </label>
            </section>
          )}
          {(page === 0 || page === 1) && (
            <>
              {data && hashKey([data.spec]) !== hashKey([spec]) && (
                <div className="notice">
                  Draft changed. Results below still show the saved run.{' '}
                  <button onClick={() => edit(data.spec)}>Reset draft</button>
                </div>
              )}
              {query.isError ? (
                <p>{error(query.error)}</p>
              ) : !data || data.state === 'running' ? (
                <section className="pad">
                  <h2>Simulating matched campaigns…</h2>
                  <p>Results will appear here. You can browse the other views while the runner works.</p>
                </section>
              ) : data.state !== 'complete' ? (
                <p>Run {data.state}. Start a new comparison to try again.</p>
              ) : (
                <>
                  <Results key={data.id} data={data} detail={page === 1} open={() => go(1)} />
                  <section className="pad">
                    <h2>Saved rules · A → B</h2>
                    <Summary plan={data.spec.a} />
                    <Summary plan={data.spec.b} />
                    <Settings options={options} a={data.spec.a.settings} b={data.spec.b.settings} />
                  </section>
                </>
              )}
            </>
          )}
          {[2, 3, 5].includes(page) && (
            <div className="actions">
              <div className="switch">
                {keys.map((k) => (
                  <button key={k} className={k === side ? 'active' : ''} onClick={() => choose(k)}>
                    {k.toUpperCase()} · {spec[k].policy}
                  </button>
                ))}
              </div>
              <Button
                size="sm"
                variant="outline"
                onClick={() => {
                  choose(other)
                  update({ [other]: plan })
                }}
              >
                <Copy size={14} /> Copy to {other.toUpperCase()}
              </Button>
              <Button size="sm" variant="ghost" onClick={() => change({ settings: original })}>
                <RotateCcw size={14} />
                Reset draft values
              </Button>
            </div>
          )}
          {page === 2 && (
            <>
              <Strategy plan={plan} change={change} />
              <section className="pad">
                <div className="panelhead">
                  <h2>Prototype rules</h2>
                  <Button className="push" size="sm" variant="outline" onClick={() => go(3)}>
                    Save preset <ArrowRight size={14} />
                  </Button>
                </div>
                <p>
                  Edit {side.toUpperCase()} only. Changes stay in this draft until you run, save or
                  explicitly apply them. Time controls actual turns. The board’s estimate stays fixed.
                </p>
                {Array.from(new Set(options.map((o) => o.section))).map((section) => (
                  <div className="group" key={section}>
                    <h3>{section}</h3>
                    {options
                      .filter((o) => o.section === section)
                      .map((o) => (
                        <div className="rule" key={o.key}>
                          <label htmlFor={o.key}>{o.label}</label>
                          <small>
                            {o.min} to {o.max}
                          </small>
                          <span>Base {o.value}</span>
                          <span className={other}>
                            {other.toUpperCase()} &nbsp;{spec[other].settings[o.key]}
                          </span>
                          <input
                            id={o.key}
                            type="number"
                            min={o.min}
                            max={o.max}
                            value={Number.isNaN(plan.settings[o.key]) ? '' : plan.settings[o.key]}
                            onChange={(e) =>
                              change({ settings: { ...plan.settings, [o.key]: e.target.valueAsNumber } })
                            }
                          />
                        </div>
                      ))}
                  </div>
                ))}
              </section>
            </>
          )}
          {page === 3 && (
            <>
              <section className="pad">
                <h2>Save {side.toUpperCase()} as a preset</h2>
                <p>
                  Reuse a name to create a new version. Rollback copies an earlier version to the top of
                  its history. Game settings stay separate.
                </p>
                {valid && <Save save={store} />}
              </section>
              {presets.map((v) => (
                <section className="pad" key={v.name + ':' + v.version}>
                  <div className="panelhead">
                    <h2>
                      {v.name} · v{v.version}
                    </h2>
                    <span className="minor">
                      {v.plan.policy} · {title(v.plan.posting)}
                    </span>
                    <a
                      className="push link"
                      download={v.name + '-v' + v.version + '.json'}
                      href={
                        'data:application/json;charset=utf-8,' +
                        encodeURIComponent(JSON.stringify(v, null, 2))
                      }
                    >
                      <Download size={15} />
                      JSON
                    </a>
                  </div>
                  <Summary plan={v.plan} />
                  <p>Selected draft → saved version</p>
                  <Settings options={options} a={plan.settings} b={v.plan.settings} />
                  <div className="actions">
                    {keys.map((k) => (
                      <Button key={k} variant="outline" size="sm" onClick={() => load(v, k)}>
                        Load {k.toUpperCase()}
                      </Button>
                    ))}
                    {presets.some((x) => x.name === v.name && x.version > v.version) && (
                      <Button variant="ghost" size="sm" onClick={() => store(v.name, v.plan)}>
                        <RotateCcw size={14} />
                        Rollback to v{v.version}
                      </Button>
                    )}
                  </div>
                </section>
              ))}
            </>
          )}
          {page === 4 && (
            <section className="scroll">
              <table>
                <thead>
                  <tr>
                    {['Run', 'Started (UTC)', 'A / B', 'Weeks', 'Seeds', 'Build', 'State', ''].map(
                      (x) => (
                        <th key={x}>{x}</th>
                      ),
                    )}
                  </tr>
                </thead>
                <tbody>
                  {runs.map((r) => (
                    <tr key={r.id}>
                      <td>#{r.id}</td>
                      <td>{r.created}</td>
                      <td>
                        {r.spec.a.policy} / {r.spec.b.policy}
                      </td>
                      <td>{r.spec.weeks}</td>
                      <td>
                        {r.spec.seed}–{r.spec.seed + r.spec.trials - 1}
                      </td>
                      <td>{r.revision}</td>
                      <td>{r.state}</td>
                      <td>
                        <Button
                          size="sm"
                          variant="outline"
                          onClick={() => {
                            select(r.id)
                            edit(r.spec)
                            go(0)
                          }}
                        >
                          Open
                        </Button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </section>
          )}
          {page === 5 && valid && <Game key={side} plan={plan} seed={spec.seed} options={options} />}
        </article>
      </main>
    </div>
  )
}

function App() {
  const q = useLibrary({
    query: {
      refetchInterval: (q) => (q.state.data?.runs.some((r) => r.state === 'running') ? 2000 : false),
    },
  })
  return q.data ? (
    <Dashboard library={q.data} refresh={() => void q.refetch()} />
  ) : (
    <p>{q.isError ? error(q.error) : 'Loading Guild Balance Lab…'}</p>
  )
}
createRoot(document.getElementById('root')!).render(
  <QueryClientProvider client={qc}>
    <App />
  </QueryClientProvider>,
)
