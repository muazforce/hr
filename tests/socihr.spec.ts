import { test, expect } from '@playwright/test';

const BASE_URL = process.env.BASE_URL || 'http://localhost:5173';

test.describe('SociHR E2E Test Suite', () => {

  test.beforeEach(async ({ page }) => {
    await page.goto(`${BASE_URL}/`);
    await expect(page).toHaveTitle(/SociHR/i);

    await page.fill('#username', 'admin');
    await page.fill('#password', 'admin');
    await page.click('#login-btn');

    await page.waitForURL(`${BASE_URL}/dashboard`);
    await expect(page.getByRole('heading', { name: 'Dashboard', exact: true })).toBeVisible({ timeout: 15000 });
  });

  test('1. Verify Dashboard Metrics and AI Insights', async ({ page }) => {
    await expect(page.locator('text=Loading dashboard data...')).not.toBeVisible({ timeout: 20000 });

    await expect(page.locator('text=Overall Completion Rate')).toBeVisible({ timeout: 15000 });
    await expect(page.locator('text=Staff Leaderboard')).toBeVisible({ timeout: 15000 });
    await expect(page.locator('text=Platform Breakdown')).toBeVisible({ timeout: 15000 });

    const aiButton = page.locator('button:has-text("Ask AI")');
    if (await aiButton.isVisible()) {
      await expect(aiButton).toBeEnabled();
    }
  });

  test('2. Company Management Flow (Create, Check, Delete)', async ({ page }) => {
    await page.click('text=Companies');
    await page.waitForURL(`${BASE_URL}/company`);
    await expect(page.locator('h1.page-title')).toContainText('Company Management');

    await page.click('button:has-text("Add Company")');
    const testCompanyName = 'Playwright Test Company BHD';
    await page.fill('input[placeholder="e.g. Muaz Force SDN BHD"]', testCompanyName);
    await page.click('button[type="submit"]:has-text("Add Company")');

    await expect(page.locator(`text=${testCompanyName}`)).toBeVisible({ timeout: 10000 });

    const companyCard = page.locator('.card', { hasText: testCompanyName });
    await companyCard.hover();
    const deleteBtn = companyCard.locator('button[title="Delete Company"]');
    await deleteBtn.click();

    await page.getByRole('button', { name: 'Confirm' }).click();
    
    await expect(page.locator(`text=${testCompanyName}`)).not.toBeVisible({ timeout: 10000 });
  });

  test('3. Department Management Flow (Create, Check, Delete)', async ({ page }) => {
    await page.click('text=Departments');
    await page.waitForURL(`${BASE_URL}/departments`);
    await expect(page.locator('h1.page-title')).toContainText('Department Management');

    await page.click('button:has-text("Add Department")');
    const testDeptName = 'PLAYWRIGHT QA DEPT';
    await page.fill('#department-name', testDeptName);
    await page.click('button[type="submit"]:has-text("Add Department")');

    await expect(page.locator(`text=${testDeptName}`)).toBeVisible({ timeout: 10000 });

    const deptCard = page.locator('.card', { hasText: testDeptName });
    await deptCard.hover();
    const deleteBtn = deptCard.locator('button[title="Delete Department"]');
    await deleteBtn.click();

    await page.getByRole('button', { name: 'Confirm' }).click();

    await expect(page.locator(`text=${testDeptName}`)).not.toBeVisible({ timeout: 10000 });
  });

  test('4. Staff Management Flow (Create, Filter, Edit, Delete)', async ({ page }) => {
    await page.click('text=Staff');
    await page.waitForURL(`${BASE_URL}/staff`);
    await expect(page.locator('h1.page-title')).toContainText('Staff');

    await page.click('#add-staff-btn');
    const staffName = 'Playwright Employee';
    await page.fill('#staff-name', staffName);
    
    await page.selectOption('#staff-dept', { index: 1 });
    await page.fill('#staff-position', 'Test Automation Engineer');
    await page.click('#staff-save-btn');

    await page.fill('#search-staff', staffName);
    await expect(page.locator('table').getByText(staffName)).toBeVisible({ timeout: 10000 });

    const row = page.locator('tr', { hasText: staffName });
    await row.locator('button[title="Delete staff permanently"]').click();

    await page.getByRole('button', { name: 'Delete' }).click();

    await expect(page.locator('table').getByText(staffName)).not.toBeVisible({ timeout: 10000 });
  });

  test('5. Monitoring Session Flow (Create, Edit Date/Platform/Company, Delete)', async ({ page }) => {
    await page.click('text=Monitoring');
    await page.waitForURL(`${BASE_URL}/monitoring`);
    await expect(page.locator('h1.mon-hdr-title')).toContainText('Monitoring');

    const sessionItems = page.locator('.sesh-item');
    const initialCount = await sessionItems.count();

    await page.click('#create-session-btn');

    const testDate = '2026-08-15';
    await page.fill('input[type="date"]', testDate);
    await page.click('button:has-text("Next: Select Company")');

    await page.locator('input[type="checkbox"]').first().check();
    await page.click('button:has-text("Next: Select Platform")');

    await page.locator('input[type="checkbox"]').first().check();
    await page.click('button[type="submit"]:has-text("Launch Session")');

    await expect(page.locator('.sesh-item')).toHaveCount(initialCount + 1, { timeout: 10000 });
    const postCount = await sessionItems.count();

    const activeSessionItem = page.locator('.sesh-item').first();
    const editBtn = activeSessionItem.locator('button[title="Edit Session"]');
    await editBtn.click();

    const editDateVal = '2026-08-20';
    await page.fill('input[type="date"]', editDateVal);
    await page.click('button:has-text("Next: Companies")');

    const firstCheckbox = page.locator('input[type="checkbox"]').first();
    if (await firstCheckbox.isChecked()) {
      await firstCheckbox.uncheck();
    }
    await page.locator('input[type="checkbox"]').nth(1).check();
    await page.click('button:has-text("Next: Platforms")');

    await page.locator('input[type="checkbox"]').first().uncheck();
    await page.locator('input[type="checkbox"]').nth(1).check();
    await page.click('button[type="submit"]:has-text("Save Changes")');

    await expect(page.locator('.sesh-item').first().locator('.sesh-item-date')).toContainText('2026', { timeout: 10000 });

    const deleteSeshBtn = page.locator('.sesh-item').first().locator('button[title="Delete"]');
    await deleteSeshBtn.click();

    await page.getByRole('button', { name: 'Confirm' }).click();

    await expect(page.locator('.sesh-item')).toHaveCount(postCount - 1, { timeout: 10000 });
  });

  test('6. Navigation to Other Pages & Logging Out', async ({ page }) => {
    await page.click('text=Snapshots');
    await page.waitForURL(`${BASE_URL}/snapshots`);
    await expect(page.locator('h1.page-title')).toContainText('Dashboard Snapshots');

    await page.click('text=Audit Trail');
    await page.waitForURL(`${BASE_URL}/audit`);
    await expect(page.locator('h1.page-title')).toContainText('Audit Trail');

    await page.click('text=Reports');
    await page.waitForURL(`${BASE_URL}/reports`);
    await expect(page.locator('h1.page-title')).toContainText('Report Center');

    await page.click('#logout-btn');
    await page.waitForURL(`${BASE_URL}/`);
    await expect(page.locator('#username')).toBeVisible();
  });
});
