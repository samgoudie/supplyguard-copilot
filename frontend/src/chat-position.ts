export interface ChatPosition { x: number; y: number }
export interface ChatSize { width: number; height: number }

export function clampChatPosition(position: ChatPosition, panel: ChatSize, viewport: ChatSize): ChatPosition {
  return {
    x: Math.max(0, Math.min(position.x, viewport.width - panel.width)),
    y: Math.max(0, Math.min(position.y, viewport.height - panel.height)),
  };
}
