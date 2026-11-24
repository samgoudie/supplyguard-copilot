export type ScenarioShortfallBand = 'red' | 'yellow' | 'green' | 'unknown';

export function scenarioShortfallBand(
  baselineDay: number | null,
  scenarioDay: number | null,
  horizonDays: number,
): ScenarioShortfallBand {
  const firstDay = baselineDay === null ? scenarioDay
    : scenarioDay === null ? baselineDay : Math.min(baselineDay, scenarioDay);
  if (firstDay === null) return horizonDays >= 29 ? 'green' : 'unknown';
  if (firstDay <= 7) return 'red';
  if (firstDay <= 29) return 'yellow';
  return 'green';
}
