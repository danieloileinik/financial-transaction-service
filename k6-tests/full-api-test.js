import http from 'k6/http';
import exec from 'k6/execution';
import { check, sleep } from 'k6';
import { Rate } from 'k6/metrics';

const baseUrl = (__ENV.BASE_URL || '').replace(/\/+$/, '');
const atmPassword = __ENV.ATM_PASSWORD;
const errorRate = new Rate('error_rate');

if (!/^https:\/\//.test(baseUrl) && !/^http:\/\/(localhost|127\.0\.0\.1|\[::1\])(:\d+)?$/.test(baseUrl)) {
    throw new Error('Set BASE_URL to an HTTPS test instance or a loopback URL');
}
if (!atmPassword) {
    throw new Error('Set ATM_PASSWORD for the test instance');
}

export const options = {
    ...(__ENV.SMOKE === '1'
        ? { vus: 1, iterations: 1 }
        : { stages: [
            { duration: '5s', target: 15 },
            { duration: '10s', target: 30 },
            { duration: '5s', target: 0 },
        ] }),
    maxRedirects: 0,
    thresholds: {
        http_req_duration: ['p(95)<1000'],
        http_req_failed: ['rate<0.05'],
        error_rate: ['rate<0.1'],
        checks: ['rate>0.9'],
    },
};

function observe(name, success) {
    errorRate.add(!success);
    return check(success, { [name]: result => result });
}

function json(response) {
    try {
        return response.json();
    } catch {
        return null;
    }
}

function post(path, body, token, key) {
    const headers = { 'Content-Type': 'application/json' };
    if (token) headers.Authorization = 'Bearer ' + token;
    if (key) headers['Idempotency-Key'] = key;
    return http.post(baseUrl + path, JSON.stringify(body), { headers });
}

function authenticate(path, body) {
    const response = post(path, body);
    const token = json(response) ?? response.body;
    return observe('Authentication succeeds', response.status === 200 && typeof token === 'string' && token.length > 50)
        ? token
        : null;
}

function getBalance(token) {
    const response = http.get(baseUrl + '/api/accounts/balance', {
        headers: { Authorization: 'Bearer ' + token },
    });
    const balance = json(response)?.balance;
    return observe('Balance is returned', response.status === 200 && typeof balance === 'number')
        ? balance
        : null;
}

export function setup() {
    if (!observe('Health check succeeds', http.get(baseUrl + '/health').status === 200)) {
        exec.test.abort('Test instance is unavailable');
    }

    const atmToken = authenticate('/api/auth/atm', { password: atmPassword });
    if (atmToken === null) exec.test.abort('ATM authentication failed');
    return { atmToken };
}

let account;
export default function ({ atmToken }) {
    if (!account) {
        const pin = String(Math.floor(Math.random() * 10000)).padStart(4, '0');
        const registered = post('/api/accounts/register', { pin, password: crypto.randomUUID() });
        const id = json(registered)?.id;
        if (!observe('Registration succeeds', registered.status === 200 && typeof id === 'string')) return;

        const token = authenticate('/api/auth/user/atm', { accountId: id, pin });
        if (token === null) return;
        account = { id, token };
    }

    const initialBalance = getBalance(account.token);
    if (initialBalance === null) return;

    const deposit = post('/api/accounts/deposit/atm', { accountId: account.id, amount: 500 }, atmToken, crypto.randomUUID());
    if (!observe('Confirmed deposit succeeds', deposit.status === 204)) return;

    const withdrawal = post('/api/accounts/withdraw/atm', { amount: 200 }, account.token, crypto.randomUUID());
    if (!observe('Withdrawal succeeds', withdrawal.status === 204)) return;

    const finalBalance = getBalance(account.token);
    observe('Final balance increases by 300', finalBalance === initialBalance + 300);
    sleep(0.3);
}
