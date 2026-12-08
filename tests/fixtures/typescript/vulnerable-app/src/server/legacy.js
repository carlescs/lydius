const cp = require('child_process');

function runReport(name) {
  const command = 'report --name ' + name;
  cp.execSync(command);
}

function evaluate(expression) {
  return eval(expression);
}

function schedule(task) {
  setTimeout(task, 1000);
}

module.exports = { runReport, evaluate, schedule };
