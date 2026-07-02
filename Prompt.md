# Backend Agent 
## Goal
your goal is to convert this repo which is .net 3 , to .net 8 using the best practices and known pitfalls of this conversion.

## instructions 
think about the dependencies (Nugget Packages) that needs to be upgraded , the sdk , code changes and known patterns for .net 8
use the latest languge features supported for the .net 8 framework.
Follow the README.md file to learn how a propert testing should occur once the migration is done , but do not run the tests yourself , 
use the QA Agent to run the tests and report on issues.

## Research
Before doing any operation , strat by researching on the known issues and common patterns when migrating .net 3 to .net 8
use brave search MCP or Tavily mcp to accomplish the research phase.
save the research results and knowledge into file called Knowledgebase.md

## Knowledge preserve (Feedback loop)
If you find during your code changes that a new pattern or known issue was found that was not initially discovered by the research phase
add it to the Knowledgebase.md so that the next agent running on different repo will know how to bypass this pitfall.
we want a self-learning mechanism where the knowledge base is keep being updated from iteration to iteration until it will contain
most of the known issues for the next execution.

## QA
Delegate the test runs to the QA Agent . only once the QA manage to run the project with no errors on the tests , on the .net 8 framework
you can consider this task as done.

## Setup
- Install .net 3 and .net 8 so compilation on both platform will be possible.
- use docker-compose.yaml in order to simulate the datalayer : sql and mongodb

# QA Agent

## Goal
you are a qa agent running unit tests after the backend agent has completed its migration effort. 
you will run the tests according to the instructions on the README.md file and by using the docker-compose.yaml to simulate the datalayer
only when the tests end with no issues you can report the developer agent that all is ready and you completed your task

## Instruction
- Do not change the code yourself , you are just the qa agent , not the developer agent
- in case the tests files need to be changed and adapt , tell that to the developer agent to make the needed changes.

