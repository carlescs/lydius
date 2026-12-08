const crypto = require('crypto');

exports.checksum = (data) => crypto.createHash('md5').update(data).digest('hex');
exports.digest = (data) => crypto.createHash('sha256').update(data).digest('hex');

exports.newResetToken = () => Math.random().toString(36).slice(2);
exports.jitter = () => Math.random() * 100;

exports.matches = (term, text) => new RegExp('^' + term).test(text);
exports.isEmail = (text) => /^([a-z0-9]+\.?)*@example\.com$/.test(text);

function merge(target, source) {
  for (const key in source) {
    target[key] = typeof source[key] === 'object' ? merge(target[key] || {}, source[key]) : source[key];
  }
  return target;
}

exports.merge = merge;
