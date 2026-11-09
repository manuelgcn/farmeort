export type AuditEntityName = 'Skill' | 'Tournament';

export interface AuditLogFilters {
  entityName: AuditEntityName;
  entityId: number;
  from: string;
  to: string;
}

export interface AuditLog {
  id: number;
  occurredAt: string;
  entityName: AuditEntityName;
  entityId: number;
  description: string;
  responsibleUser: string;
}
