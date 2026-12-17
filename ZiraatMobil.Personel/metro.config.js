const { getDefaultConfig } = require('expo/metro-config');
const path = require('path');

const projectRoot = __dirname;
const sharedNodeModules = path.resolve(projectRoot, '../ZiraatMobil.App/node_modules');

const config = getDefaultConfig(projectRoot);
config.watchFolders = [projectRoot, sharedNodeModules];
config.resolver.nodeModulesPaths = [
  path.resolve(projectRoot, 'node_modules'),
  sharedNodeModules,
];

module.exports = config;
