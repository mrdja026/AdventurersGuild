import { useEffect, useRef, useState } from 'react'
import * as ec from 'echarts/core'
import { LineChart, BarChart } from 'echarts/charts'
import { GridComponent, TooltipComponent } from 'echarts/components'
import { CanvasRenderer } from 'echarts/renderers'
import {
  type CellContext,
  flexRender,
  getCoreRowModel,
  getSortedRowModel,
  useReactTable,
  type ColumnDef,
} from '@tanstack/react-table'
import { ArrowUpDown, ChevronRight, TrendingUp } from 'lucide-react'
import type { Hero, Result } from './api'
ec.use([LineChart, BarChart, GridComponent, TooltipComponent, CanvasRenderer])
const colors = ['#55e1be', '#b49aff']
const fmt = (n: number) => n.toLocaleString('en-US', { maximumFractionDigits: 1 })
const diff = (n: number) => (n > 0 ? '+' : '') + fmt(n)
const metrics: Record<string, string> = {
  cash: 'Treasury',
  work: 'Shift income',
  bounty: 'Bounties',
  bills: 'Obligations',
  payroll: 'Wages & shares',
  debt: 'Arrears',
  overdue: 'Ever in arrears (%)',
  skill: 'Skill points',
  growth: 'Attribute progress',
  xp: 'Class XP',
  levels: 'Levels gained',
  levelTwo: 'Reached level 2 (%)',
  sent: 'Dispatched',
  finished: 'Returned',
  wins: 'Victories',
  injuries: 'Injuries',
  missed: 'Missed orders',
  lostJobs: 'Missed jobs',
  rests: 'Forced rests',
}

function Chart({
  values,
  labels,
  small = false,
}: {
  values: number[][]
  labels: string[]
  small?: boolean
}) {
  const ref = useRef<HTMLDivElement>(null)
  useEffect(() => {
    const el = ref.current!
    const chart = ec.init(el)
    const bar = labels.length === 1
    chart.setOption({
      animation: false,
      color: colors,
      grid: small
        ? { top: 2, bottom: 2, left: 2, right: 2 }
        : { top: 14, right: 18, left: 52, bottom: 30 },
      tooltip: small
        ? undefined
        : {
            trigger: 'axis',
            renderMode: 'richText',
            backgroundColor: '#1a283a',
            borderColor: '#334359',
            textStyle: { color: '#edf3ff' },
          },
      xAxis: {
        type: 'category',
        data: labels,
        show: !small,
        boundaryGap: bar,
        axisTick: { show: false },
        axisLabel: { color: '#91a5bd', fontSize: 11 },
        axisLine: { show: false },
      },
      yAxis: {
        type: 'value',
        show: !small,
        scale: small,
        splitNumber: 4,
        axisLabel: { color: '#91a5bd', fontSize: 11 },
        splitLine: { lineStyle: { color: '#253449', type: 'dashed' } },
      },
      series: values.map((data, i) => ({
        type: bar ? 'bar' : 'line',
        name: i ? 'B' : 'A',
        data: data.map((n) => +n.toFixed(2)),
        barMaxWidth: 72,
        symbol: 'circle',
        symbolSize: small ? 0 : 5,
        showSymbol: !small && labels.length < 18,
        lineStyle: { width: small ? 1.6 : 2.5, type: i ? 'dashed' : 'solid' },
        areaStyle: bar
          ? undefined
          : {
              color: new ec.graphic.LinearGradient(0, 0, 0, 1, [
                { offset: 0, color: colors[i] + '40' },
                { offset: 1, color: colors[i] + '00' },
              ]),
            },
      })),
    })
    const observer = new ResizeObserver(() => chart.resize())
    observer.observe(el)
    return () => {
      observer.disconnect()
      chart.dispose()
    }
  }, [JSON.stringify([values, labels])])
  return (
    <div
      ref={ref}
      className={small ? 'spark' : 'chart'}
      role="img"
      aria-label="Weekly comparison of A and B"
    />
  )
}

function Table<T>({
  rows,
  columns,
  select,
  selected,
}: {
  rows: T[]
  columns: ColumnDef<T>[]
  select?: (i: number) => void
  selected?: number
}) {
  const table = useReactTable({
    data: rows,
    columns,
    getCoreRowModel: getCoreRowModel(),
    getSortedRowModel: getSortedRowModel(),
    autoResetPageIndex: false,
  })
  return (
    <div className="scroll">
      <table>
        <thead>
          {table.getHeaderGroups().map((g) => (
            <tr key={g.id}>
              {g.headers.map((h) => (
                <th key={h.id}>
                  <button onClick={h.column.getToggleSortingHandler()}>
                    {flexRender(h.column.columnDef.header, h.getContext())}
                    {h.column.getIsSorted() ? (
                      h.column.getIsSorted() === 'asc' ? (
                        ' ↑'
                      ) : (
                        ' ↓'
                      )
                    ) : (
                      <ArrowUpDown size={10} />
                    )}
                  </button>
                </th>
              ))}
            </tr>
          ))}
        </thead>
        <tbody>
          {table.getRowModel().rows.map((r) => (
            <tr
              key={r.id}
              tabIndex={select ? 0 : undefined}
              className={selected === r.index ? 'picked' : ''}
              onKeyDown={(e) => {
                if (e.key === 'Enter') select?.(r.index)
              }}
              onClick={() => select?.(r.index)}
            >
              {r.getVisibleCells().map((c) => (
                <td key={c.id}>{flexRender(c.column.columnDef.cell, c.getContext())}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

function Roster({ data, detail, open }: { data: Result; detail: boolean; open: () => void }) {
  const [index, pick] = useState(0),
    [week, at] = useState(data.spec.weeks - 1),
    [side, show] = useState(1),
    [metric, set] = useState<'xp' | 'skill' | 'level' | 'morale'>('xp')
  const heroes = data.results[side].sample[week],
    h = heroes[index]
  const columns: ColumnDef<Hero>[] = [
    {
      accessorKey: 'name',
      header: 'Hero',
      cell: ({ row: { original: r } }) => (
        <span className="person">
          <i>{r.role.slice(0, 2)}</i>
          <b>{r.name}</b>
          <small>{r.role}</small>
        </span>
      ),
    },
    ...['level', 'xp', 'skill', 'rank', 'earned', 'morale', 'recovery'].map((key, i) => ({
      accessorKey: key,
      header: ['Lvl', 'XP', 'Skill', 'Main rank', 'Work (c)', 'Morale', 'Recovery'][i],
    })),
  ]
  return (
    <>
      <section>
        <div className="panelhead">
          <h2>Hero development</h2>
          <span className="minor">Seed {data.spec.seed}</span>
          <div className="push switch">
            {[0, 1].map((i) => (
              <button key={i} className={side === i ? 'active' : ''} onClick={() => show(i)}>
                {i ? 'B' : 'A'}
              </button>
            ))}
          </div>
          {detail ? (
            <select aria-label="Week" value={week} onChange={(e) => at(+e.target.value)}>
              {data.results[0].sample.map((_, j) => (
                <option key={j} value={j}>
                  Week {j + 1}
                </option>
              ))}
            </select>
          ) : (
            <button className="link" onClick={open}>
              Full profiles <ChevronRight size={15} />
            </button>
          )}
        </div>
        <Table
          rows={heroes}
          columns={columns}
          selected={detail ? index : undefined}
          select={(i) => {
            pick(i)
            if (!detail) open()
          }}
        />
        <p className="foot">
          One matched campaign · Main rank uses each hero’s first specialty. Recovery is measured in
          blocks.
        </p>
      </section>
      {detail && (
        <div className="pair">
          <section className="pad">
            <div className="panelhead">
              <h2>
                {h.name} · {h.role}
              </h2>
              <span className="minor push">
                Week {week + 1} · {side ? 'B' : 'A'}
              </span>
            </div>
            {['Strength', 'Dexterity', 'Constitution', 'Intelligence', 'Wisdom', 'Charisma'].map(
              (name, j) => (
                <div key={name} className="attribute">
                  <span>{name}</span>
                  <strong>{h.scores[j]}</strong>
                  <span className="minor">{fmt(h.progress[j])} progress</span>
                </div>
              ),
            )}
            <p className="foot">Perks · {h.perks.join(' / ') || 'None selected'}</p>
          </section>
          <section>
            <div className="panelhead">
              <h2>{h.name} across both runs</h2>
              <select
                value={metric}
                className="push"
                aria-label="Hero metric"
                onChange={(e) => set(e.target.value as typeof metric)}
              >
                {['xp', 'skill', 'level', 'morale'].map((m) => (
                  <option key={m} value={m}>
                    {m.toUpperCase()}
                  </option>
                ))}
              </select>
            </div>
            <Chart
              values={data.results.map((s) =>
                s.sample.map((w) => w.find((x) => x.id === h.id)![metric]),
              )}
              labels={data.results[0].sample.map((_, i) => 'W' + (i + 1))}
            />
          </section>
        </div>
      )}
    </>
  )
}

export function Results({ data, detail, open }: { data: Result; detail: boolean; open: () => void }) {
  const [metric, set] = useState('cash')
  const { trials, weeks, seed, a, b } = data.spec
  const series = (key: string) =>
    data.results.map((s) =>
      s.totals.map((t) => (t[key] / trials) * (['overdue', 'levelTwo'].includes(key) ? 100 : 1)),
    )
  const last = (key: string) => series(key).map((s) => s.at(-1)!)
  const labels = data.results[0].totals.map((_, i) => 'W' + (i + 1))
  const rows = Object.entries(metrics).map(([key, name]) => {
    const [x, y] = last(key)
    return { name, x, y, d: y - x }
  })
  const cols: ColumnDef<(typeof rows)[number]>[] = [
    { accessorKey: 'name', header: 'Measure' },
    ...['x', 'y', 'd'].map((key, i) => ({
      accessorKey: key,
      header: ['A', 'B', 'Δ B − A'][i],
      cell: ({ getValue }: CellContext<(typeof rows)[number], unknown>) => (
        <span className={['a', 'b', ''][i]}>
          {i === 2 ? diff(Number(getValue())) : fmt(Number(getValue()))}
        </span>
      ),
    })),
  ]
  return (
    <>
      <div className="legend">
        <span className="a">
          <i />A · {a.policy}
        </span>
        <span className="b">
          <i />B · {b.policy}
        </span>
        <span>
          Run #{data.id} · {weeks}w · Seeds {seed}–{seed + trials - 1}
        </span>
        <span className="push">Build {data.revision}</span>
      </div>
      {!detail && (
        <>
          <div className="kpis">
            {['cash', 'skill', 'levels', 'injuries'].map((k) => {
              const [x, y] = last(k)
              return (
                <button key={k} className={metric === k ? 'kpi current' : 'kpi'} onClick={() => set(k)}>
                  <span className="minor">
                    {metrics[k]}
                    {k === 'cash' ? ' (c)' : ''}
                  </span>
                  <div>
                    <small className="b">B &nbsp;</small>
                    <strong>{fmt(y)}</strong>
                    <span className="delta">Δ {diff(y - x)}</span>
                  </div>
                  <small className="a">A &nbsp;{fmt(x)}</small>
                  <Chart small values={series(k)} labels={labels} />
                </button>
              )
            })}
          </div>
          <div className="pair overview">
            <section>
              <div className="panelhead">
                <TrendingUp className="a" size={18} />
                <h2>Weekly trend</h2>
                <select
                  className="push"
                  aria-label="Trend metric"
                  value={metric}
                  onChange={(e) => set(e.target.value)}
                >
                  {Object.entries(metrics).map(([k, v]) => (
                    <option key={k} value={k}>
                      {v}
                    </option>
                  ))}
                </select>
              </div>
              <Chart values={series(metric)} labels={labels} />
              <p className="foot">
                Mean per guild · Cumulative through week {weeks} · Delta compares B with A
              </p>
            </section>
            <section>
              <div className="panelhead">
                <h2>Expedition record</h2>
                <span className="push minor">All {fmt(trials)} starts</span>
              </div>
              <div className="missions">
                {data.results.map(({ totals }, i) => {
                  const t = totals.at(-1)!,
                    pct = t.finished ? (100 * t.wins) / t.finished : 0
                  return (
                    <div key={i} className={i ? 'b' : 'a'}>
                      <div className="flex items-center justify-between">
                        <b>
                          {i ? 'B' : 'A'} ·{' '}
                          {t.sent ? [a, b][i].posting.replace(/([a-z])([A-Z])/g, '$1 $2') : 'At home'}
                        </b>
                        <strong>{t.finished ? fmt(pct) + '%' : '—'}</strong>
                      </div>
                      <div className="track">
                        <div style={{ width: pct + '%' }} />
                      </div>
                      <small>
                        {fmt(t.wins)} wins / {fmt(t.finished)} returned · {fmt(t.sent - t.finished)}{' '}
                        pending
                      </small>
                    </div>
                  )
                })}
              </div>
              <p className="foot">Win rate includes only trips home by the cutoff.</p>
            </section>
          </div>
        </>
      )}
      <Roster data={data} detail={detail} open={open} />
      {!detail && (
        <section>
          <div className="panelhead">
            <h2>Guild outcomes</h2>
            <span className="push minor">Per guild · Week {weeks}</span>
          </div>
          <Table rows={rows} columns={cols} />
          <p className="foot">
            Income and obligations in copper. Payroll is included in obligations. Level 2 counts guilds
            with at least one promoted hero. Injuries count each hero on each defeated return.
          </p>
        </section>
      )}
    </>
  )
}
