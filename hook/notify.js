'use strict';

const net = require('net');

const PIPE_PATH = '\\\\.\\pipe\\BidoofAgentNotify';

function finish() {
  process.stdout.write('{}\n');
  process.exit(0);
}

function sendSignal() {
  let done = false;
  const complete = () => {
    if (!done) {
      done = true;
      finish();
    }
  };

  const client = net.createConnection(PIPE_PATH, () => {
    client.end('NOTIFY\n');
  });

  client.setTimeout(500);
  client.on('timeout', () => {
    client.destroy();
    complete();
  });
  client.on('error', () => {
    complete();
  });
  client.on('close', () => {
    complete();
  });
}

// Read Antigravity hook JSON payload from stdin
let rawInput = '';
let handled = false;

const stdinTimeout = setTimeout(() => {
  if (!handled) {
    handled = true;
    sendSignal();
  }
}, 400);

process.stdin.setEncoding('utf8');
process.stdin.on('data', (chunk) => {
  rawInput += chunk;
});

process.stdin.on('end', () => {
  if (handled) return;
  handled = true;
  clearTimeout(stdinTimeout);

  try {
    if (rawInput.trim()) {
      const payload = JSON.parse(rawInput);

      // Do not ring if the user manually canceled the turn.
      if (payload.terminationReason === 'USER_CANCELED') {
        finish();
        return;
      }

      // Do not ring if background tasks are still running and will wake the agent.
      if (payload.fullyIdle === false) {
        finish();
        return;
      }
    }
  } catch {
    // If stdin wasn't JSON (e.g. manual test), still trigger notification.
  }

  sendSignal();
});

process.stdin.on('error', () => {
  if (!handled) {
    handled = true;
    clearTimeout(stdinTimeout);
    sendSignal();
  }
});
