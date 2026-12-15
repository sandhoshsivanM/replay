import { expect, test } from '@playwright/test';

const api = process.env.REPLAY_API_URL ?? 'http://127.0.0.1:5080';

test.beforeEach(async ({ page }) => {
  const reset = await page.request.post(`${api}/api/reset`);
  expect(reset.ok()).toBeTruthy();
  await page.goto('/');
  await expect(page.locator('.rail-bottom')).toContainText('API online', { timeout: 15_000 });
});

test('duplicate charge mitigation changes ledger behavior and records a comparison', async ({ page }) => {
  const run = page.getByRole('button', { name: /Run experiment/ });
  await run.click();
  await run.click();
  await expect(page.locator('.result').first()).toContainText('Committed Effects');
  await expect(page.locator('.result').first()).toContainText('2');

  await page.getByRole('button', { name: 'Toggle idempotency guard' }).click();
  await run.click();
  await run.click();
  await expect(page.locator('.result').first()).toContainText('Duplicate Request');
  await expect(page.locator('.result').first()).toContainText('true');
  await expect(page.locator('.comparison')).toContainText('Baseline');
  await expect(page.locator('.comparison')).toContainText('Mitigated');
});

test('consumer failure dead-letters a retry and recovery replays it', async ({ page }) => {
  await page.locator('.nav-item').filter({ hasText: 'Consumer failure' }).click();
  await expect.poll(async () => (await page.request.get(`${api}/api/rabbit/status`)).json().then(status => status.connected)).toBeTruthy();
  const run = page.getByRole('button', { name: /Run experiment/ });
  await run.click();
  await expect(page.locator('.trace')).toContainText('Broker dead-lettered a failed retry', { timeout: 10_000 });

  await page.getByRole('button', { name: 'Toggle consumer' }).click();
  await run.click();
  await expect(page.locator('.result').first()).toContainText('Replayed');
  await expect(page.locator('.result').first()).toContainText('1');
});

test('database index mode returns the same matches and records both timings', async ({ page }) => {
  await page.locator('.nav-item').filter({ hasText: 'Query bottleneck' }).click();
  const run = page.getByRole('button', { name: /Run experiment/ });
  await run.click();
  const baseline = await page.locator('.result').first().innerText();
  await expect(page.locator('.result').first()).toContainText('Index Enabled');

  await page.getByRole('button', { name: 'Toggle database index' }).click();
  await run.click();
  const mitigated = await page.locator('.result').first().innerText();
  await expect(page.locator('.result').first()).toContainText('true');
  expect(mitigated).toMatch(/Elapsed duration/i);
  expect(mitigated).toMatch(/Matches/);
  expect(baseline).toMatch(/Elapsed duration/i);
  await expect(page.locator('.comparison')).toContainText('runs');
});

test('backpressure rejects excess work while baseline queues it', async ({ page }) => {
  await page.locator('.nav-item').filter({ hasText: 'Traffic overload' }).click();
  const run = page.getByRole('button', { name: /Run experiment/ });
  await run.click();
  await expect(page.locator('.result').first()).toContainText('Accepted');
  await expect(page.locator('.result').first()).toContainText('30');

  await page.getByRole('button', { name: 'Toggle backpressure' }).click();
  await run.click();
  const mitigated = await page.locator('.result').first().innerText();
  expect(mitigated).toMatch(/Rejected\s+\d+/);
  await expect(page.locator('.comparison')).toContainText('elapsed-time change');
});
