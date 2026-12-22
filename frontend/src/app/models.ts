export type LotState = 'Queued' | 'Processing' | 'OnHold' | 'Completed';

export type E10State = 
|'Productive' | 'Standby' | 'Engineering' 
| 'ScheduledDown' | 'UnscheduledDown' | 'NoScheduledDown';

export interface Lot {
    id: number;
    lotNumber: string;
    product: string;
    waferCount: number;
    state: LotState;
    holdReason?: string | null;
    step: string;
    stepSequence: number;
    equipment: string | null;
}

export interface LotHistoryItem {
    action: string;
    stepName: string;
    equipmentName: string | null;
    comments: string | null;
    timestamp: string;
}

export interface LotDetail {
    id: number;
    lotNumber: string;
    product: string;
    waferCount: number;
    state: LotState;
    holdReason?: string | null;
    createdAt: string;
    step: string;
    equipment: string | null;
    history: LotHistoryItem[];
}

export interface Tool {
    id: number;
    name: string;
    state: E10State;
    stateSince: string;
    step: string;
    runningLot: string | null;
}

export interface WipRow {
    sequence: number;
    step: string;
    queued: number;
    processing: number;
    onHold: number;
}

export interface Summary {
    activeLots: number;
    lotsOnHold: number;
    toolsDown: number;
    completed24h: number;
}