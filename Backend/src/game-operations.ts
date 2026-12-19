import { Injectable, Module, OnModuleInit } from '@nestjs/common';
import { Economy, EconomyModule, LedgerInput, validateLedger } from './economy';
import { GrantInput, Inventory, InventoryModule, validateGrant } from './inventory';
import { Operations } from './operations';
import { Progression, ProgressionModule, validateXp, XpInput } from './progression';

type Purchase = LedgerInput & GrantInput;
type Reward = XpInput & GrantInput;

@Injectable()
export class GameOperations implements OnModuleInit {
  constructor(
    private readonly operations: Operations,
    private readonly economy: Economy,
    private readonly inventory: Inventory,
    private readonly progression: Progression,
  ) {}

  onModuleInit() {
    for (const [kind, type] of [['ECONOMY_CREDIT', 'CREDIT'], ['ECONOMY_DEBIT', 'DEBIT']] as const) {
      this.operations.addHandler(kind, {
        validate: payload => validateLedger(payload as LedgerInput),
        apply: (tx, operation) => this.economy.postInTransaction(
          tx, operation.accountId, operation.characterId, type, operation.payload as LedgerInput,
        ),
      });
    }
    this.operations.addHandler('INVENTORY_GRANT', {
      validate: payload => validateGrant(payload as GrantInput),
      apply: (tx, operation) => this.inventory.acquireInTransaction(tx, operation.characterId, operation.payload as GrantInput),
    });
    this.operations.addHandler('XP_AWARD', {
      validate: payload => validateXp(payload as XpInput),
      apply: (tx, operation) => this.progression.awardInTransaction(tx, operation.accountId, operation.characterId, operation.payload as XpInput),
    });
    this.operations.addHandler('PURCHASE', {
      validate: payload => {
        validateLedger(payload as Purchase);
        validateGrant(payload as Purchase);
      },
      apply: async (tx, operation) => {
        const payload = operation.payload as Purchase;
        const ledger = await this.economy.postInTransaction(tx, operation.accountId, operation.characterId, 'DEBIT', payload);
        const inventory = await this.inventory.acquireInTransaction(tx, operation.characterId, payload);
        return { ledger, inventory };
      },
    });
    this.operations.addHandler('REWARD', {
      validate: payload => {
        validateXp(payload as Reward);
        validateGrant(payload as Reward);
      },
      apply: async (tx, operation) => {
        const payload = operation.payload as Reward;
        const progression = await this.progression.awardInTransaction(tx, operation.accountId, operation.characterId, payload);
        const inventory = await this.inventory.acquireInTransaction(tx, operation.characterId, payload);
        return { progression, inventory };
      },
    });
  }
}

@Module({ imports: [EconomyModule, InventoryModule, ProgressionModule], providers: [GameOperations] })
export class GameOperationsModule {}
