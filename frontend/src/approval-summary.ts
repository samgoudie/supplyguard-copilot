import type { SupplyCase } from './contracts.ts';

export function approvalSummary(item: Pick<SupplyCase, 'proposal' | 'forecast' | 'candidates'>, expired = false) {
  const proposal = item.proposal?.summary.trim() ?? '';
  const explicitReason = /^Human review required:/i.test(proposal);
  const priceShockReason = explicitReason && /three times its usual price/i.test(proposal);
  const days = item.forecast?.daysUntilStockout;
  const forecast = days != null && Number.isFinite(days) && days >= 0
    ? `A shortfall was projected in ${new Intl.NumberFormat('en-GB', { maximumFractionDigits: 1 }).format(days)} days at assessment.`
    : item.forecast && days === null ? 'No shortfall was projected within the assessed horizon.' : null;
  const available = item.candidates.filter(candidate =>
    candidate.eligible && Number.isFinite(candidate.availableUnits) && candidate.availableUnits > 0).length;
  const suppliers = item.candidates.length
    ? `${available} eligible ${available === 1 ? 'supplier had' : 'suppliers had'} available stock at assessment.`
    : null;

  return {
    reason: explicitReason ? proposal : expired
      ? 'A reviewer was required to approve the recommendation before a simulated action could be recorded.'
      : 'A reviewer must approve the recommendation before a simulated action can be recorded.',
    trigger: priceShockReason ? expired
      ? 'The price increase required human review.'
      : 'The price increase requires human review.' : null,
    context: [forecast, explicitReason ? null : suppliers].filter((value): value is string => value !== null),
    detail: !explicitReason && proposal ? proposal : null,
  };
}
