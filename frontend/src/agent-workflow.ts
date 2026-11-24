export interface AgentWorkflowSelection {
  pinned: number | null;
  hovered: number | null;
}

export type AgentWorkflowAction =
  | { type: 'hover'; index: number }
  | { type: 'leave' }
  | { type: 'toggle'; index: number }
  | { type: 'dismiss' };

export function updateAgentWorkflow(state: AgentWorkflowSelection, action: AgentWorkflowAction): AgentWorkflowSelection {
  switch (action.type) {
    case 'hover': return { ...state, hovered: action.index };
    case 'leave': return { ...state, hovered: null };
    case 'toggle': return { pinned: state.pinned === action.index ? null : action.index, hovered: null };
    case 'dismiss': return { pinned: null, hovered: null };
  }
}
